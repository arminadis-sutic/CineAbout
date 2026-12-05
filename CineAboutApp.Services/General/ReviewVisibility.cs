using CineAboutApp.Models.Enums;
using CineAboutApp.Services.Database;

namespace CineAboutApp.Services.General
{
    public static class ReviewVisibility
    {
        public static IQueryable<Review> Visible(this IQueryable<Review> reviews) =>
            reviews.Where(r => r.Status != ReviewStatus.Removed);

        public static bool IsVisible(ReviewStatus status) => status != ReviewStatus.Removed;
    }
}
