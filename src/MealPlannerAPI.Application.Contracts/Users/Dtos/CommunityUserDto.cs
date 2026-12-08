using MealPlannerAPI.Enums;
using MealPlannerAPI.Recipes.Dtos;
using System;
using Volo.Abp.Application.Dtos;

namespace MealPlannerAPI.Users.Dtos
{
    public class CommunityUserDto : EntityDto<Guid>
    {
        public string UserName { get; set; } = null!;
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public string? AvatarUrl { get; set; }
        public int RecipesCreated { get; set; }
        public int Followers { get; set; }
        public int Following { get; set; }
        public string? Specialty { get; set; }
        public bool IsFollowedByCurrentUser { get; set; }
        public bool FollowsCurrentUser { get; set; }
        public VisibilityLevel ProfileVisibility { get; set; }  
        public bool IsRestricted { get; set; }

        public RecipeSummaryDto? RecentRecipe {  get; set; }
    }
}
