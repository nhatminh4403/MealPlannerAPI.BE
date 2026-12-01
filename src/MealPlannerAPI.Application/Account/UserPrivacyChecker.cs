using MealPlannerAPI.Enums;
using MealPlannerAPI.Users;
using MealPlannerAPI.Users.Dtos;
using MealPlannerAPI.Users.Interfaces;
using MealPlannerAPI.Users.Services;
using System;
using System.Collections.Generic;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic;
using System.Threading.Tasks;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Users;
using System.Linq;

namespace MealPlannerAPI.Account
{
    public class UserPrivacyChecker : IUserPrivacyChecker, ITransientDependency
    {
        private readonly IRepository<UserProfile, Guid> _users;
        private readonly IUserFollowRepository _follows;
        private readonly ICurrentUser _currentUser;
        private readonly IAsyncQueryableExecuter _executer;

        public UserPrivacyChecker(IRepository<UserProfile, Guid> users, IUserFollowRepository follows,
                                  ICurrentUser currentUser, IAsyncQueryableExecuter executer)
        {
            (_users, _follows, _currentUser, _executer) = (users, follows, currentUser, executer);
        }

        public async Task<bool> CanViewAsync(Guid ownerId, PrivacyScope scope)
        {
            if (_currentUser.Id == ownerId) return true;                       // owners always see their own

            var owner = (await _users.GetQueryableAsync()).Where(u => u.Id == ownerId);
            var level = await _executer.FirstOrDefaultAsync(scope switch       // unknown user -> default (Private) -> denied
            {
                PrivacyScope.Profile => owner.Select(u => u.ProfileVisibility),
                PrivacyScope.Recipes => owner.Select(u => u.RecipesVisibility),
                _ => owner.Select(u => u.ShoppingListVisibility)
            });

            if (level == VisibilityLevel.Public)
            {
                return true;
            }

            if (_currentUser.Id is not Guid me || level == VisibilityLevel.Private)
            {
                return false;
            }

            // FriendsOnly: the viewer follows the owner (use && for mutual follow instead)
            return await _follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == ownerId);
        }

        public async Task EnsureCanViewAsync(Guid ownerId, PrivacyScope scope)
        {
            if (!await CanViewAsync(ownerId, scope))
            {
                throw new AbpAuthorizationException("This content is private.");
            }
        }

        // Needs IsFollowedByCurrentUser to be filled already (call after FillFollowStateAsync)
        public void ApplyRestriction(IEnumerable<CommunityUserDto> dtos)
        {
            var me = _currentUser.Id;
            foreach (var dto in dtos)
            {
                dto.IsRestricted = dto.Id != me && dto.ProfileVisibility switch
                {
                    VisibilityLevel.Public => false,
                    VisibilityLevel.FriendsOnly => !dto.IsFollowedByCurrentUser,
                    _ => true
                };
            }
        }

        public async Task<IQueryable<Guid>> GetVisibleOwnerIdsAsync(PrivacyScope scope)
        {
            var me = _currentUser.Id;                       // Guid?, null for anonymous
            var users = await _users.GetQueryableAsync();
            var follows = await _follows.GetQueryableAsync();

            IQueryable<UserProfile> WithLevel(VisibilityLevel level) => scope switch
            {
                PrivacyScope.Profile => users.Where(u => u.ProfileVisibility == level),
                PrivacyScope.Recipes => users.Where(u => u.RecipesVisibility == level),
                _ => users.Where(u => u.ShoppingListVisibility == level)
            };

            var publicOwners = WithLevel(VisibilityLevel.Public).Select(u => u.Id);

            var friendOwners = WithLevel(VisibilityLevel.FriendsOnly)
                .Where(u => follows.Any(f => f.FollowerId == me && f.FolloweeId == u.Id))
                .Select(u => u.Id);

            var ownId = users.Where(u => u.Id == me).Select(u => u.Id);   // empty for anonymous

            return publicOwners.Union(friendOwners).Union(ownId);
        }
    }
}
