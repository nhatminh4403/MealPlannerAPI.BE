using MealPlannerAPI.Dashboard;
using MealPlannerAPI.Enums;
using MealPlannerAPI.Hubs;
using MealPlannerAPI.Mappings.Recipes;
using MealPlannerAPI.Nutritions;
using MealPlannerAPI.Permissions;
using MealPlannerAPI.Recipes.Dtos;
using MealPlannerAPI.Recipes.Services;
using MealPlannerAPI.Users;
using MealPlannerAPI.Users.Services;
using MealPlannerAPI.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.Users;
using static MealPlannerAPI.Permissions.MealPlannerAPIPermissions;


namespace MealPlannerAPI.Recipes
{
    [RemoteService(false)]
    public class RecipeAppService : CrudAppService<Recipe,
                                                    RecipeDto,
                                                    RecipeSummaryDto,
                                                    Guid,
                                                    GetRecipesInput,
                                                    CreateUpdateRecipeDto,
                                                    CreateUpdateRecipeDto>, IRecipeAppService

    {
        #region D.Injections
        private readonly IRecipeRepository _recipeRepository;
        private readonly IIdentityUserRepository _identityUserRepository;
        private readonly RecipeToRecipeDtoMapper _toRecipeDtoMapper;
        private readonly RecipeToRecipeSummaryDtoMapper _toSummaryDtoMapper;
        private readonly RecipeIngredientToRecipeIngredientDtoMapper _toIngredientDtoMapper;
        private readonly CreateUpdateRecipeDtoToRecipeMapper _toRecipeMapper;
        private readonly TrendingRecipeCache _trendingCache;
        private readonly IMealPlannerHubPublisher _hub;
        private readonly NutritionCalculator _nutritionCalculator;
        private readonly ILogger<RecipeAppService> _logger;
        private readonly ITrendingRecipeRefreshService _trendingRefresh;
        private readonly IUserPrivacyChecker _userPrivacyChecker;
        #endregion

        #region Contructor & Policy Configuration
        public RecipeAppService(IRecipeRepository recipeRepository,
                                IIdentityUserRepository identityUserRepository,
                                RecipeToRecipeDtoMapper toRecipeDtoMapper,
                                RecipeToRecipeSummaryDtoMapper toSummaryDtoMapper,
                                RecipeIngredientToRecipeIngredientDtoMapper toIngredientDtoMapper,
                                CreateUpdateRecipeDtoToRecipeMapper toRecipeMapper,
                                TrendingRecipeCache trendingCache,
                                IMealPlannerHubPublisher hub,
                                NutritionCalculator nutritionCalculator,
                                ILogger<RecipeAppService> logger,
                                ITrendingRecipeRefreshService trendingRefresh,
                                IUserPrivacyChecker userPrivacyChecker) : base(recipeRepository)
        {
            _recipeRepository = recipeRepository;
            _identityUserRepository = identityUserRepository;
            _toRecipeDtoMapper = toRecipeDtoMapper;
            _toSummaryDtoMapper = toSummaryDtoMapper;
            _toIngredientDtoMapper = toIngredientDtoMapper;
            _toRecipeMapper = toRecipeMapper;
            _trendingCache = trendingCache;
            _hub = hub;
            ConfigurePolicies();
            _nutritionCalculator = nutritionCalculator;
            _logger = logger;
            _trendingRefresh = trendingRefresh;
            _userPrivacyChecker = userPrivacyChecker;
        }

        private void ConfigurePolicies()
        {
            GetPolicyName = null;
            GetListPolicyName = MealPlannerAPIPermissions.Recipes.Default;
            CreatePolicyName = MealPlannerAPIPermissions.Recipes.Create;
            UpdatePolicyName = MealPlannerAPIPermissions.Recipes.Update;
            DeletePolicyName = MealPlannerAPIPermissions.Recipes.Delete;
        }
        #endregion

        #region ABP's CrudAppService Overrides
        [Authorize(MealPlannerAPIPermissions.Recipes.Create)]
        public async override Task<RecipeDto> CreateAsync(CreateUpdateRecipeDto input)
        {
            var recipe = new Recipe(
                id: GuidGenerator.Create(),
                name: input.Name,
                cuisine: input.Cuisine,
                difficulty: input.Difficulty,
                cookingTimeMinutes: input.CookingTimeMinutes,
                prepTimeMinutes: input.PrepTimeMinutes,
                servings: input.Servings,
                description: input.Description,
                urlSlug: UrlSlugGenerator.GenerateRecipeSlug(input.Name, CurrentUser.SurName + CurrentUser.Name),
                authorId: CurrentUser.GetId())
            {
                ImageUrl = input.ImageUrl
            };
            recipe.SetTags(input.Tags);
            recipe.SetInstructions(input.Instructions);

            foreach (var i in input.Ingredients)
                if (i.Id.HasValue)
                {
                    recipe.AddIngredient(i.Id.Value,
                                         i.Name,
                                         i.Quantity,
                                         i.DisplayQuantity,
                                         i.NutritionId);

                }

            await Repository.InsertAsync(recipe, autoSave: true);
            await InvalidateTrendingAsync();

            return await MapToRecipeDtoAsync(recipe);

        }

        [Authorize(MealPlannerAPIPermissions.Recipes.Delete)]
        public async override Task DeleteAsync(Guid id)
        {
            var recipe = await _recipeRepository.GetAsync(id);
            if (recipe != null)
            {
                await Repository.DeleteAsync(recipe, autoSave: true);
                await InvalidateTrendingAsync();

            }
            else
            {
                throw new EntityNotFoundException(typeof(Recipe), id);
            }
        }
        [AllowAnonymous]
        public async override Task<RecipeDto> GetAsync(Guid id)
        {
            var recipe = await _recipeRepository.GetAsync(id);
            if (recipe == null)
            {
                throw new EntityNotFoundException(typeof(Recipe), id);

            }
            if (!await _userPrivacyChecker.CanViewAsync(recipe.AuthorId, PrivacyScope.Recipes))
                throw new EntityNotFoundException(typeof(Recipe), id);
            var dto = await MapToRecipeDtoAsync(recipe);
            return dto;
        }

        [AllowAnonymous]
        public async Task<RecipeDto> GetBySlug(string slug)
        {
            var recipe = await _recipeRepository.GetBySlug(slug);
            if (recipe == null)
            {
                throw new EntityNotFoundException(typeof(Recipe), slug);

            }
            if (!await _userPrivacyChecker.CanViewAsync(recipe.AuthorId, PrivacyScope.Recipes))
                throw new EntityNotFoundException(typeof(Recipe), slug);
            var dto = await MapToRecipeDtoAsync(recipe);
            return dto;
        }
        [AllowAnonymous]
        public async override Task<PagedResultDto<RecipeSummaryDto>> GetListAsync(GetRecipesInput input)
        {
            var query = await _recipeRepository.GetQueryableAsync();
            var visible = await _userPrivacyChecker.GetVisibleOwnerIdsAsync(PrivacyScope.Recipes);
            query = query.Where(r => visible.Contains(r.AuthorId));
            if (!string.IsNullOrWhiteSpace(input.SearchTerm))
                query = query.Where(r =>
                    r.Name.Contains(input.SearchTerm) ||
                    r.Description.Contains(input.SearchTerm));

            if (!string.IsNullOrWhiteSpace(input.Cuisine))
            {
                query = query.Where(r => r.Cuisine == input.Cuisine);
            }

            if (input.Difficulty.HasValue)
            {
                if (input.Difficulty.Value != Enums.DifficultyLevel.Any)
                {
                    query = query.Where(r => r.Difficulty == input.Difficulty.Value);
                }

            }

            if (input.MaxTotalTimeMinutes.HasValue)
            {
                query = query.Where(r =>
                    r.CookingTimeMinutes + r.PrepTimeMinutes <= input.MaxTotalTimeMinutes.Value);
            }

            if (input.Vegetarian == true)
            {
                query = query.Where(r => r.Tags != null && (r.Tags.Contains("vegetarian") || r.Tags.Contains("vegan")));
            }

            query = ApplySorting(query, input.Sorting);

            var totalCount = await AsyncExecuter.CountAsync(query);

            var recipes = await AsyncExecuter.ToListAsync(
                query.Skip(input.SkipCount)
                     .Take(input.MaxResultCount));

            return new PagedResultDto<RecipeSummaryDto>(
                totalCount,
                recipes.Select(MapToSummaryDto).ToList());
        }

        [Authorize(MealPlannerAPIPermissions.Recipes.Update)]
        public async override Task<RecipeDto> UpdateAsync(Guid id, CreateUpdateRecipeDto input)
        {
            var recipe = await _recipeRepository.GetAsync(id);
            var previousRating = recipe.Rating;

            _toRecipeMapper.Map(input, recipe);

            recipe.SetTags(input.Tags);
            recipe.SetInstructions(input.Instructions);
            recipe.ReplaceIngredients(input.Ingredients.Select(i =>
            (
                i.Id, // Pass the ID from the DTO (which is already Guid?)
                i.Name,
                Quantity: i.Quantity, // Cast decimal to float
                i.DisplayQuantity,
                i.NutritionId
            )));

            await Repository.UpdateAsync(recipe, autoSave: true);
            if (recipe.Rating != previousRating)
                await InvalidateTrendingAsync();

            return await MapToRecipeDtoAsync(recipe);
        }
        #endregion


        [AllowAnonymous]
        public async Task<PagedResultDto<RecipeSummaryDto>> GetByAuthorAsync(Guid authorId, GetRecipesInput input)
        {
            if (authorId != CurrentUser.Id)
                await _userPrivacyChecker.EnsureCanViewAsync(authorId, PrivacyScope.Recipes);
            var sorting = NormalizeSorting(input.Sorting);

            var totalCount = await _recipeRepository.GetCountByAuthorAsync(authorId,
                                                                           input.SearchTerm,
                                                                           input.Cuisine,
                                                                           input.Difficulty,
                                                                           input.MaxTotalTimeMinutes,
                                                                           input.Vegetarian);

            var recipes = await _recipeRepository.GetListByAuthorAsync(authorId,
                                                                       sorting,
                                                                       input.SkipCount,
                                                                       input.MaxResultCount,
                                                                       input.SearchTerm,
                                                                       input.Cuisine,
                                                                       input.Difficulty,
                                                                       input.MaxTotalTimeMinutes,
                                                                       input.Vegetarian);

            return new PagedResultDto<RecipeSummaryDto>(totalCount,
                                                        recipes.Select(MapToSummaryDto).ToList());
        }

        [AllowAnonymous]
        public async Task<ListResultDto<RecipeSummaryDto>> GetByCuisineAsync(string cuisine)
        {
            var visible = await _userPrivacyChecker.GetVisibleOwnerIdsAsync(PrivacyScope.Recipes);

            var query = await _recipeRepository.GetListByCuisineAsync(cuisine, visible);

            return new ListResultDto<RecipeSummaryDto>(query.Select(MapToSummaryDto).ToList());
        }

        [AllowAnonymous]
        public async Task<PagedResultDto<RecipeSummaryDto>> GetTopRatedAsync(int count, Guid? authorId = null)
        {
            count = Math.Clamp(count, 1, 50);
            List<Recipe> recipes;
            if (authorId.HasValue)
            {
                if (authorId != CurrentUser.Id)
                    await _userPrivacyChecker.EnsureCanViewAsync(authorId.Value, PrivacyScope.Recipes);

                recipes = await _recipeRepository.GetTopRatedAsync(count, authorId: authorId);
            }
            else
            {
                var visible = await _userPrivacyChecker.GetVisibleOwnerIdsAsync(PrivacyScope.Recipes);
                recipes = await _recipeRepository.GetTopRatedAsync(count, visibleAuthorIds: visible);
            }

            return new PagedResultDto<RecipeSummaryDto>(recipes.Count, recipes.Select(MapToSummaryDto).ToList());
        }
        #region Trending Recipes
        [AllowAnonymous]
        public async Task<ListResultDto<TrendingRecipeDto>> GetTrendingAsync(int? maxTrendingResult = null)
        {
            var items = await _trendingCache.GetOrSetAsync(
                () => _trendingRefresh.FetchFromDbAsync());

            if (maxTrendingResult.HasValue)
            {
                items = items.Take(maxTrendingResult.Value).ToList();
            }

            return new ListResultDto<TrendingRecipeDto>(items);
        }
        public Task InvalidateTrendingCacheAsync()
        {
            return _trendingRefresh.RefreshAsync();
        }

        #endregion
        #region Private Helper Methods
        private async Task<RecipeDto> MapToRecipeDtoAsync(Recipe recipe)
        {
            var dto = _toRecipeDtoMapper.Map(recipe);

            //dto.Tags = recipe.GetTags();
            //dto.Instructions = recipe.GetInstructions();
            dto.Ingredients = _toIngredientDtoMapper.MapList(recipe.Ingredients);

            var author = await _identityUserRepository.FindAsync(recipe.AuthorId, includeDetails: false);
            dto.Author = new RecipeAuthorDto
            {
                Id = recipe.AuthorId,
                Name = !string.IsNullOrWhiteSpace(author?.Name) ? author.Name : author?.UserName ?? L["Common:Unknown"],
                UserName = author?.UserName ?? string.Empty,
                AvatarUrl = (author as UserProfile)?.AvatarUrl
            };
            await _nutritionCalculator.EnrichAsync(recipe, dto);

            return dto;
        }
        private static string? NormalizeSorting(string? sorting)
        {
            if (string.IsNullOrWhiteSpace(sorting))
                return null;

            return sorting.Replace(
                nameof(RecipeSummaryDto.TotalTimeMinutes),
                "(CookingTimeMinutes + PrepTimeMinutes)",
                StringComparison.OrdinalIgnoreCase);
        }
        private async Task InvalidateTrendingAsync()
        {
            await _trendingCache.InvalidateAsync();
            await _hub.NotifyTrendingUpdatedAsync();
        }
        private RecipeSummaryDto MapToSummaryDto(Recipe recipe)
        {
            var dto = _toSummaryDtoMapper.Map(recipe);
            dto.TotalTimeMinutes = recipe.GetTotalTimeMinutes();
            dto.Tags = recipe.GetTags();

            return dto;
        }
        private static IQueryable<Recipe> ApplySorting(IQueryable<Recipe> query, string? sorting)
        {
            var parts = (sorting ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var field = parts.FirstOrDefault()?.ToLowerInvariant();
            var desc = parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase);

            return field switch
            {
                "name" => desc ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name),
                "rating" => desc ? query.OrderByDescending(r => r.Rating) : query.OrderBy(r => r.Rating),
                "difficulty" => desc ? query.OrderByDescending(r => r.Difficulty) : query.OrderBy(r => r.Difficulty),
                "totaltimeminutes" => desc
                    ? query.OrderByDescending(r => r.CookingTimeMinutes + r.PrepTimeMinutes)
                    : query.OrderBy(r => r.CookingTimeMinutes + r.PrepTimeMinutes),
                "creationtime" => desc ? query.OrderByDescending(r => r.CreationTime) : query.OrderBy(r => r.CreationTime),
                _ => query.OrderByDescending(r => r.Rating), // default
            };
        }
        #endregion
    }
}
