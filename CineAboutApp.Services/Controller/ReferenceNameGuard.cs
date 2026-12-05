using CineAboutApp.Model;

namespace CineAboutApp.Services.Controller
{
    internal static class ReferenceNameGuard
    {
        public const int MaxLength = 200;

        public static string Normalize(string? name, string noun)
        {
            var trimmed = name?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw new FieldValidationException("name", $"{noun}: name is required.");
            }

            if (trimmed.Length > MaxLength)
            {
                throw new FieldValidationException("name", $"{noun}: name must not exceed {MaxLength} characters.");
            }

            return trimmed;
        }
    }
}
