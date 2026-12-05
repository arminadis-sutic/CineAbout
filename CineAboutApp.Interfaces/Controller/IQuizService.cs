using CineAboutApp.Models.Requests.Quiz;
using CineAboutApp.Models.Responses;
using CineAboutApp.Models.SearchObjects;

namespace CineAboutApp.Interfaces.Controller
{
    public interface IQuizService
    {
        Task<QuizStateResponse> StartDailyAsync(CancellationToken cancellationToken = default);
        Task<QuizStateResponse> StartFreeAsync(FreeQuizRequest request, CancellationToken cancellationToken = default);
        Task<QuizStateResponse> AnswerAsync(int sessionId, QuizAnswerRequest request, CancellationToken cancellationToken = default);
        Task<StreakResponse> GetStreakAsync(int? userId, CancellationToken cancellationToken = default);
        Task<LeaderboardResponse> GetLeaderboardAsync(LeaderboardPeriod period, int count, CancellationToken cancellationToken = default);
        Task<List<string>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    }
}
