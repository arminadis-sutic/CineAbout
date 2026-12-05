namespace CineAboutApp.Models.Responses.User
{
    public class UserActivityResponse
    {
        public int UserId { get; set; }
        public int RatedMoviesCount { get; set; }
        public int ReviewsCount { get; set; }
        public int ThreadsCount { get; set; }
        public int CommentsCount { get; set; }
        public int CurrentStreak { get; set; }
        public int FollowersCount { get; set; }
        public int FollowingCount { get; set; }
    }
}
