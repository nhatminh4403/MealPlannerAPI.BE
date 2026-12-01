namespace MealPlannerAPI.Enums;

public enum DifficultyLevel
{
    Any = 0,
    Easy = 1,
    Medium = 2,
    Hard = 3
}
public enum MealType
{
    Breakfast = 0,
    Lunch = 1,
    Dinner = 2,
    Snack = 3
}
public enum NotificationType
{
    RecipeShared = 0,
    MealReminder = 1,
    RecipeLiked = 2,
    RecipeCommented = 3,
    ShoppingListAlert = 4,
    NewFollower = 5,
}
public enum VisibilityLevel
{
    Private = 0,
    FriendsOnly = 1,
    Public = 2
}
public enum PrivacyScope { Profile, Recipes, ShoppingList }
public enum ShoppingItemCategory
{
    Vegetables = 0,
    Meat = 1,
    Dairy = 2,
    Pantry = 3,
    Bakery = 4,
    Frozen = 5,
    Beverages = 6,
    Other = 7
}

public enum FollowEventType { Followed = 0, Unfollowed = 1 }
public enum StatGranularity { Monthly = 0, Yearly = 1 }
