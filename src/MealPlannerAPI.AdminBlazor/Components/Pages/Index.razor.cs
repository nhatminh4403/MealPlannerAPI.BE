namespace MealPlannerAPI.AdminBlazor.Components.Pages;

public partial class Index
{
    private void Login()
    {
        Navigation.NavigateTo("/Account/Login", true);
    }
    protected override void Dispose(bool disposing)
    {
        PageLayout.ShowToolbar = true;
    }
}