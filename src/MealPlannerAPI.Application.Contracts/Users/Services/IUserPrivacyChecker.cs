using MealPlannerAPI.Enums;
using MealPlannerAPI.Users.Dtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MealPlannerAPI.Users.Services
{
    public interface IUserPrivacyChecker
    {
        Task<bool> CanViewAsync(Guid ownerId, PrivacyScope scope);
        Task EnsureCanViewAsync(Guid ownerId, PrivacyScope scope);  
        void ApplyRestriction(IEnumerable<CommunityUserDto> dtos);
        Task<IQueryable<Guid>> GetVisibleOwnerIdsAsync(PrivacyScope scope);
    }
}
