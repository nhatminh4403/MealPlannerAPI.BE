using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace MealPlannerAPI.Utilities
{
    public static class UrlSlugGenerator
    {

        public static string GenerateRecipeSlug(string recipeName, string authorName)
        {
            string text = $"{authorName}--{recipeName}";
            return text.RemoveDiacritics();
        }

        public static string GenerateAuthorSlug(string name,string surName)
        {
            string text = $"{name}_{surName}";
            return text.RemoveDiacritics() ;
        }
        private static string RemoveDiacritics(this string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;

            text = text.Replace("Đ", "D").Replace("đ", "d"); 
            text = text.Normalize(NormalizationForm.FormD);
            var chars = text.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray();
            text = new string(chars).Normalize(NormalizationForm.FormC);

            text = text.Replace(" ", "-");
            text = text.Replace("D-special-", "d")
                             .Replace("d-special-", "d");

            text = Regex.Replace(text, @"[^a-zA-Z0-9\-]", "");
            text = Regex.Replace(text, "-{2,}", "-").Trim('-');
            text = text.ToLowerInvariant();

            return text;
        }
    }
}
