using MealPlannerAPI.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace MealPlannerAPI.Recipes
{
    public interface IRecipeRepository : IRepository<Recipe, Guid>
    {
        Task<List<Recipe>> GetListByCuisineAsync(string cuisine,
                                                 IQueryable<Guid>? visibleAuthorIds = null,
                                                 CancellationToken cancellationToken = default);
        Task<List<Recipe>> GetTopRatedAsync(int count,
              Guid? authorId = null,
                                            IQueryable<Guid>? visibleAuthorIds = null,
                                            CancellationToken cancellationToken = default);

        Task<long> GetCountByAuthorAsync(Guid authorId,
                                         string? searchTerm = null,
                                         string? cuisine = null,
                                         DifficultyLevel? difficulty = null,
                                         int? maxTotalTimeMinutes = null,
                                         bool? vegetarian = null,
                                         CancellationToken cancellationToken = default);

        Task<List<Recipe>> GetListByAuthorAsync(Guid authorId,
                                                string? sorting = null,
                                                int skipCount = 0,
                                                int maxResultCount = int.MaxValue,
                                                string? searchTerm = null,
                                                string? cuisine = null,
                                                DifficultyLevel? difficulty = null,
                                                int? maxTotalTimeMinutes = null,
                                                bool? vegetarian = null,
                                                CancellationToken cancellationToken = default);

        Task<Recipe> GetBySlug(string slug, bool includeDetails = true, CancellationToken cancellationToken = default);
        Task<Dictionary<Guid, Recipe>> GetLatestByAuthorsAsync(IEnumerable<Guid> authorIds,
                                                               IQueryable<Guid>? visibleAuthorIds = null,
                                                               CancellationToken cancellationToken = default);
        Task<Dictionary<Guid, int>> GetCountsByAuthorsAsync(IEnumerable<Guid> authorIds,
                                                            CancellationToken cancellationToken = default);
    }
}
