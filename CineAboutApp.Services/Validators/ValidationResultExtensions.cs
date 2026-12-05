using CineAboutApp.Model;
using FluentValidation.Results;

namespace CineAboutApp.Services.Validators
{
    public static class ValidationResultExtensions
    {
        public static FieldValidationException ToFieldException(this ValidationResult result) =>
            new(result.Errors
                .GroupBy(error => FieldName(error.PropertyName))
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray()));

        private static string FieldName(string property)
        {
            var name = property.Split('[')[0];
            return name.Length == 0 ? "userError" : char.ToLowerInvariant(name[0]) + name[1..];
        }
    }
}
