using CineAboutApp.Models.Enums;
using CineAboutApp.Models.Requests.Reminder;
using CineAboutApp.Models.Responses;

namespace CineAboutApp.Interfaces.Controller
{
    public interface IReminderService
    {
        Task<List<UpcomingTitleResponse>> GetUpcomingAsync(ReminderMediaType type, CancellationToken cancellationToken = default);
        Task<MyPagedList<ReminderResponse>> GetMineAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
        Task<ReminderResponse> CreateAsync(ReminderInsertRequest request, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<int> DispatchDueAsync(CancellationToken cancellationToken = default);
    }
}
