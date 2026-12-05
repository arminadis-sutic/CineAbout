using CineAboutApp.Models.Requests.User;
using CineAboutApp.Services.Database;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.Validators
{
    public class UserInsertOrUpdateValidator : AbstractValidator<UserInsertOrUpdateRequest>
    {
        public UserInsertOrUpdateValidator(ApplicationDbContext db, int? userId = null, bool isAdmin = false)
        {
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("Username is required.")
                .MinimumLength(3).WithMessage("Username must have at least 3 characters.")
                .MaximumLength(50).WithMessage("Username must not exceed 50 characters.")
                .Matches("^[A-Za-z0-9.]+$").WithMessage("Username can contain only English letters (A-Z, a-z), numbers and a period.");

            RuleFor(x => x.CountryId)
                .GreaterThan(0).WithMessage("CountryId must be a positive integer.")
                .MustAsync(async (countryId, cancellation) => 
                    await db.Countries.Where(c => c.Id == countryId).FirstOrDefaultAsync() != null)
                .WithMessage("Country with the specified ID does not exist.");

            RuleFor(x => x.RoleIds!).ForEach(roleId =>
            {
                roleId.GreaterThan(0).WithMessage("Role ID must be a positive integer.");
                roleId.MustAsync(async (roleId, cancellation) => 
                    await db.Roles.Where(r => r.Id == roleId).FirstOrDefaultAsync() != null)
                    .WithMessage("Role with the specified ID does not exist.");
            }).When(x => x.RoleIds != null);

            if(userId == null)
            {
                RuleFor(x => x.Password)
                    .NotEmpty().WithMessage("Password is required.")
                    .MinimumLength(8).WithMessage("Password must have at least 8 characters.")
                    .MaximumLength(100).WithMessage("Password must not exceed 100 characters.")
                    .Matches(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,100}$")
                    .WithMessage("Password must contain at least one uppercase letter, one lowercase letter, one number and one special character (e.g. Lozinka123!).");

                RuleFor(x => x.PasswordConfirmation)
                    .Equal(x => x.Password).WithMessage("The passwords do not match.")
                    .When(x => !string.IsNullOrEmpty(x.PasswordConfirmation));
            }
            else
            {
                RuleFor(x => x.Password)
                    .MinimumLength(8).WithMessage("The new password must have at least 8 characters.")
                    .MaximumLength(100).WithMessage("The new password must not exceed 100 characters.")
                    .Matches(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,100}$")
                    .WithMessage("The new password must contain at least one uppercase letter, one lowercase letter, one number and one special character.")
                    .When(x => !string.IsNullOrEmpty(x.Password));

                RuleFor(x => x.PasswordConfirmation)
                    .Equal(x => x.Password).WithMessage("The passwords do not match.")
                    .When(x => !string.IsNullOrEmpty(x.Password));
            }

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MaximumLength(75).WithMessage("First name must not exceed 75 characters.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MaximumLength(75).WithMessage("Last name must not exceed 75 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email address is required.")
                .EmailAddress().WithMessage("Enter a valid email address in the format: name@domain.com")
                .MaximumLength(150).WithMessage("Email address must not exceed 150 characters.");

            RuleFor(x => x.Email)
                .MustAsync(async (email, cancellation) =>
                    await db.MyAppUsers.Where(u => u.Email.ToLower() == email.ToLower() && (u.Id != userId || userId == null)).FirstOrDefaultAsync() == null)
                .WithMessage("This email address is already registered to another account.");

            RuleFor(x => x.Username)
                .MustAsync(async (username, cancellation) =>
                    await db.MyAppUsers.Where(u => u.Username.ToLower() == username.ToLower() && (u.Id != userId || userId == null)).FirstOrDefaultAsync() == null)
                .WithMessage("This username is already taken.");

        }
    }
}
