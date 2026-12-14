using MealPlannerAPI.Recipes.Dtos;
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace MealPlannerAPI.Recipes.Services
{
    public interface IRecipeAppService : ICrudAppService<
        RecipeDto,
        RecipeSummaryDto,
        Guid,
        GetRecipesInput,
        CreateUpdateRecipeDto,
        CreateUpdateRecipeDto>
    {
        Task<RecipeDto> GetBySlug(string slug);
        Task<PagedResultDto<RecipeSummaryDto>> GetByAuthorAsync(Guid authorId, GetRecipesInput input);
        Task<PagedResultDto<RecipeSummaryDto>> GetTopRatedAsync(int count, Guid? authorId = null);
        Task<ListResultDto<RecipeSummaryDto>> GetByCuisineAsync(string cuisine);

        Task<ListResultDto<TrendingRecipeDto>> GetTrendingAsync(int? maxTrendingResult = null);
        Task InvalidateTrendingCacheAsync();
    }
}
