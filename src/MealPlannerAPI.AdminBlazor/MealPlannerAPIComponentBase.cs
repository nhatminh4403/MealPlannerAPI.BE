using MealPlannerAPI.Localization;
using Volo.Abp.AspNetCore.Components;

namespace MealPlannerAPI.AdminBlazor
{
    public class MealPlannerAPIComponentBase : AbpComponentBase
    {
        protected MealPlannerAPIComponentBase()
        {
            LocalizationResource = typeof(MealPlannerAPIResource);
        }
    }
}
