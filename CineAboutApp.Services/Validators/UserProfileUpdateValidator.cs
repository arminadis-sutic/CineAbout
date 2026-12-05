using CineAboutApp.Models.Requests.User;
using FluentValidation;

namespace CineAboutApp.Services.Validators
{
    public class UserProfileUpdateValidator : AbstractValidator<UserProfileUpdateRequest>
    {
        public UserProfileUpdateValidator()
        {
            RuleFor(x => x.Bio)
                .MaximumLength(500).WithMessage("Bio must not exceed 500 characters.");

            RuleFor(x => x.CityId)
                .GreaterThanOrEqualTo(0).WithMessage("The selected city is not valid.");

            RuleFor(x => x.Phone)
                .Matches(@"^\+?[0-9\s\-\/\(\)]{7,20}$")
                .When(x => !string.IsNullOrEmpty(x.Phone))
                .WithMessage("Invalid phone number format. Enter it as: +387 61 123 456 or 061123456.");

            RuleFor(x => x.DateOfBirth)
                .Must(d => d!.Value.Date <= DateTime.UtcNow.Date && d.Value.Year >= 1900)
                .When(x => x.DateOfBirth.HasValue)
                .WithMessage("Date of birth must be between the year 1900 and today.");
        }
    }
}
