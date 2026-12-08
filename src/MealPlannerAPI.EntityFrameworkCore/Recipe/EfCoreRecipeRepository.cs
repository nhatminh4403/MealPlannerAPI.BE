using MealPlannerAPI.EntityFrameworkCore;
using MealPlannerAPI.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace MealPlannerAPI.Recipes
{
    public class EfCoreRecipeRepository : EfCoreRepository<MealPlannerAPIDbContext, Recipe, Guid>, IRecipeRepository
    {
        public EfCoreRecipeRepository(IDbContextProvider<MealPlannerAPIDbContext> dbContextProvider) : base(dbContextProvider)
        {
        }
        public async Task<Recipe> GetBySlug(string slug, bool includeDetails = true, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();

            var query = includeDetails
                ? dbSet.Include(r => r.Ingredients).ThenInclude(i => i.Nutrition)
                : dbSet.AsQueryable();

            return await query.FirstOrDefaultAsync(r => r.UrlSlug == slug, cancellationToken)
                   ?? throw new EntityNotFoundException(typeof(Recipe), slug);        }
        public async override Task<Recipe> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();

            var query = includeDetails
                ? dbSet.Include(r => r.Ingredients).ThenInclude(i => i.Nutrition)
                : dbSet.AsQueryable();

            return await query.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                   ?? throw new EntityNotFoundException(typeof(Recipe), id);
        }

        public async Task<List<Recipe>> GetListByCuisineAsync(string cuisine,
                                                              IQueryable<Guid>? visibleAuthorIds = null,
                                                              CancellationToken cancellationToken = default)
        {
            var query = (await GetDbSetAsync()).AsNoTracking().Where(r => r.Cuisine == cuisine);

            if (visibleAuthorIds != null)
                query = query.Where(r => visibleAuthorIds.Contains(r.AuthorId));

            return await query.ToListAsync(cancellationToken);
        }

        public async Task<List<Recipe>> GetTopRatedAsync(int count,
                                                         Guid? authorId = null,
                                                         IQueryable<Guid>? visibleAuthorIds = null,
                                                         CancellationToken cancellationToken = default)
        {
            var query = (await GetDbSetAsync()).AsNoTracking();

            query = query.Where(r => r.Rating > 0);

            if (authorId.HasValue)
            {
                query = query.Where(r => r.AuthorId == authorId.Value);
                Console.WriteLine("author id : {0} \n",authorId.Value);
            }

            if (visibleAuthorIds != null)
            {
                query = query.Where(r => visibleAuthorIds.Contains(r.AuthorId));
            }

            return await query.OrderByDescending(r => r.Rating).Take(count).ToListAsync(cancellationToken);
        }
        private static IQueryable<Recipe> ApplyAuthorFilters(IQueryable<Recipe> query,
                                                             Guid authorId,
                                                             string? searchTerm,
                                                             string? cuisine,
                                                             DifficultyLevel? difficulty,
                                                             int? maxTotalTimeMinutes,
                                                             bool? vegetarian)
        {
            query = query.Where(r => r.AuthorId == authorId);



            if (!string.IsNullOrWhiteSpace(searchTerm))
                query = query.Where(r => r.Name.Contains(searchTerm) ||
                                         r.Description.Contains(searchTerm));

            if (!string.IsNullOrWhiteSpace(cuisine))
                query = query.Where(r => r.Cuisine == cuisine);

            if (difficulty.HasValue && difficulty.Value != DifficultyLevel.Any)
                query = query.Where(r => r.Difficulty == difficulty.Value); ;

            if (maxTotalTimeMinutes.HasValue)
                query = query.Where(r => r.CookingTimeMinutes + r.PrepTimeMinutes <= maxTotalTimeMinutes.Value);

            if (vegetarian == true)
                query = query.Where(r => r.Tags != null && r.Tags.Contains("vegetarian"));


            return query;
        }

        public async Task<long> GetCountByAuthorAsync(Guid authorId,
                                                      string? searchTerm = null,
                                                      string? cuisine = null,
                                                      DifficultyLevel? difficulty = null,
                                                      int? maxTotalTimeMinutes = null,
                                                      bool? vegetarian = null,
                                                      CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            var query = ApplyAuthorFilters(dbSet.AsNoTracking(),
                                           authorId,
                                           searchTerm,
                                           cuisine,
                                           difficulty,
                                           maxTotalTimeMinutes,
                                           vegetarian);

            return await query.LongCountAsync(cancellationToken);
        }

        public async Task<List<Recipe>> GetListByAuthorAsync(Guid authorId,
                                                             string? sorting = null,
                                                             int skipCount = 0,
                                                             int maxResultCount = int.MaxValue,
                                                             string? searchTerm = null,
                                                             string? cuisine = null,
                                                             DifficultyLevel? difficulty = null,
                                                             int? maxTotalTimeMinutes = null,
                                                             bool? vegetarian = null,
                                                             CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            var query = ApplyAuthorFilters(dbSet.AsNoTracking(),
                                           authorId,
                                           searchTerm,
                                           cuisine,
                                           difficulty,
                                           maxTotalTimeMinutes,
                                           vegetarian);

            query = !string.IsNullOrWhiteSpace(sorting) ? query.OrderBy(sorting) : query.OrderByDescending(r => r.Rating);

            return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(cancellationToken);
        }
        // EfCoreRecipeRepository
        public async Task<Dictionary<Guid, Recipe>> GetLatestByAuthorsAsync(
            IEnumerable<Guid> authorIds,
            IQueryable<Guid>? visibleAuthorIds = null,
            CancellationToken cancellationToken = default)
        {
            var ids = authorIds.ToList();
            var query = (await GetDbSetAsync()).AsNoTracking()
                                               .Where(r => ids.Contains(r.AuthorId));

            if (visibleAuthorIds != null)
                query = query.Where(r => visibleAuthorIds.Contains(r.AuthorId));

            var latest = await query
                .GroupBy(r => r.AuthorId)
                .Select(g => g.OrderByDescending(r => r.CreationTime).First())
                .ToListAsync(cancellationToken);

            return latest.ToDictionary(r => r.AuthorId);
        }

        public async Task<Dictionary<Guid, int>> GetCountsByAuthorsAsync(IEnumerable<Guid> authorIds,
                                                                         CancellationToken cancellationToken = default)
        {
            var ids = authorIds.ToList();

            return await (await GetDbSetAsync())
                .AsNoTracking()
                .Where(r => ids.Contains(r.AuthorId))
                .GroupBy(r => r.AuthorId)
                .Select(g => new { AuthorId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AuthorId, x => x.Count, cancellationToken);
        }
    }
}
