using CineAboutApp.Services.Database;

namespace CineAboutApp.Services.General
{
    public static class FollowableAccounts
    {
        public static IQueryable<MyAppUser> Followable(this IQueryable<MyAppUser> users) =>
            users.Where(u => u.IsActive && !u.IsDeleted);

        public static bool IsFollowable(MyAppUser user) => user.IsActive && !user.IsDeleted;
    }
}
