using CineAboutApp.Interfaces.General;
using CineAboutApp.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.General
{
    public static class ProfilePrivacy
    {
        public const string Refusal = "Profile not found or is private.";

        public static async Task<bool> CanViewAsync(ApplicationDbContext db, IIdentityService identity, int userId, CancellationToken cancellationToken)
        {
            if (identity.IsAdmin() || identity.GetCurrentUserIdNullable() == userId)
                return true;

            return await db.UserProfiles.AsNoTracking().AnyAsync(p => p.UserId == userId && p.IsProfilePublic, cancellationToken);
        }
    }
}
