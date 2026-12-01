using MealPlannerAPI.Enums;
using MealPlannerAPI.Users;
using MealPlannerAPI.Users.Dtos;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace MealPlannerAPI.Account
{
    public abstract class UserAppServiceBase : MealPlannerAPIAppService
    {
        protected readonly IIdentityUserRepository IdentityUserRepository;
        private ILookupNormalizer LookupNormalizer => LazyServiceProvider.LazyGetRequiredService<ILookupNormalizer>();
        protected UserAppServiceBase(IIdentityUserRepository identityUserRepository)
            => IdentityUserRepository = identityUserRepository;

        protected async Task<UserProfile> GetUserProfileAsync(Guid? userId = null,
                                                              string? userName = null,
                                                              CancellationToken cancellationToken = default)
        {
            if (userId.HasValue && !string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException("Pass either userId or userName, not both.");
            }

            Volo.Abp.Identity.IdentityUser? identityUser;

            if (!string.IsNullOrWhiteSpace(userName))
            {
                identityUser = await IdentityUserRepository.FindByNormalizedUserNameAsync(
                   normalizedUserName:  LookupNormalizer.NormalizeName(userName),
                    cancellationToken: cancellationToken);

                if (identityUser == null)
                    throw new EntityNotFoundException(typeof(UserProfile), userName);
            }


            else
            {
                identityUser = await IdentityUserRepository.GetAsync(
                    userId ?? CurrentUser.GetId(),
                    cancellationToken: cancellationToken);
            }

            if (identityUser is UserProfile profile) return profile;

            return new UserProfile(identityUser.Id, identityUser.UserName, identityUser.Email, identityUser.TenantId)
            {
                Name = identityUser.Name,
                Surname = identityUser.Surname
            };
        }
    }
}
