using CineAboutApp.Interfaces.Controller;
using CineAboutApp.Interfaces.General;
using CineAboutApp.Model;
using CineAboutApp.Models.Enums;
using CineAboutApp.Models.Requests.Reminder;
using CineAboutApp.Models.Responses;
using CineAboutApp.Models.SearchObjects;
using CineAboutApp.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.Controller
{
    public class ReminderService(
        ApplicationDbContext db,
        IIdentityService identity,
        ITmdbClient tmdb,
        IUserNotifier notifier) : IReminderService
    {
        private const int MaxEpisodeTitleLength = 200;

        public async Task<List<UpcomingTitleResponse>> GetUpcomingAsync(ReminderMediaType type, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();
            var today = DateTime.UtcNow.Date;

            var upcoming = (await tmdb.GetUpcomingAsync(type, cancellationToken))
                .Where(t => t.ReleaseDate.Date >= today)
                .ToList();

            var reminded = (await db.Reminders.AsNoTracking()
                    .Where(r => r.UserId == userId && r.MediaType == type)
                    .Select(r => new { r.TmdbId, r.SeasonNumber, r.EpisodeNumber })
                    .ToListAsync(cancellationToken))
                .Select(r => (r.TmdbId, r.SeasonNumber, r.EpisodeNumber))
                .ToHashSet();

            return upcoming.Select(t => new UpcomingTitleResponse
            {
                TmdbId = t.Id,
                MediaType = type,
                SeasonNumber = t.SeasonNumber,
                EpisodeNumber = t.EpisodeNumber,
                EpisodeTitle = t.EpisodeTitle,
                Title = t.Title,
                Overview = t.Overview,
                PosterUrl = t.PosterUrl,
                ReleaseDate = t.ReleaseDate,
                DaysUntilRelease = (t.ReleaseDate.Date - today).Days,
                HasReminder = reminded.Contains((t.Id, t.SeasonNumber, t.EpisodeNumber))
            }).ToList();
        }

        public async Task<MyPagedList<ReminderResponse>> GetMineAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, BaseSearchObject.MaxPageSize);

            var query = db.Reminders.AsNoTracking().Where(r => r.UserId == userId);
            var total = await query.CountAsync(cancellationToken);
            var reminders = await query
                .OrderBy(r => r.ReleaseDate).ThenBy(r => r.Id)
                .Skip((pageNumber - 1) * pageSize).Take(pageSize)
                .ToListAsync(cancellationToken);

            return new MyPagedList<ReminderResponse>(reminders.Select(ToResponse).ToList(), total, pageNumber, pageSize);
        }

        public async Task<ReminderResponse> CreateAsync(ReminderInsertRequest request, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();
            var type = request.MediaType;
            var isEpisode = type == ReminderMediaType.Episode;
            if (isEpisode && (request.SeasonNumber == null || request.EpisodeNumber == null))
                throw new BusinessException("An episode needs a season number and an episode number.");

            var season = isEpisode ? request.SeasonNumber : null;
            var episode = isEpisode ? request.EpisodeNumber : null;

            if (await db.Reminders.AnyAsync(r => r.UserId == userId && r.TmdbId == request.TmdbId && r.MediaType == type
                    && r.SeasonNumber == season && r.EpisodeNumber == episode, cancellationToken))
                throw new BusinessException("A reminder for this title already exists.");

            var title = (isEpisode
                    ? await tmdb.GetEpisodeAsync(request.TmdbId, season!.Value, episode!.Value, cancellationToken)
                    : await tmdb.GetTitleAsync(request.TmdbId, type, cancellationToken))
                ?? throw new NotFoundException("Naslov ili datum izlaska nije pronađen u TMDB bazi.");

            if (title.ReleaseDate.Date < DateTime.UtcNow.Date)
                throw new BusinessException("This title has already been released. Reminders can only be set for upcoming titles.");

            var episodeTitle = isEpisode ? title.EpisodeTitle : null;
            var reminder = new Reminder
            {
                UserId = userId,
                TmdbId = title.Id,
                MediaType = type,
                SeasonNumber = season,
                EpisodeNumber = episode,
                EpisodeTitle = episodeTitle?.Length > MaxEpisodeTitleLength ? episodeTitle[..MaxEpisodeTitleLength] : episodeTitle,
                Title = title.Title,
                PosterUrl = title.PosterUrl,
                ReleaseDate = title.ReleaseDate.Date,
                NotificationSent = false
            };
            db.Reminders.Add(reminder);
            await db.SaveChangesAsync(cancellationToken);

            return ToResponse(reminder);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();
            var removed = await db.Reminders
                .Where(r => r.Id == id && r.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);

            if (removed == 0)
                throw new NotFoundException("Reminder", id);
        }

        public async Task<int> DispatchDueAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;
            var due = await db.Reminders
                .Where(r => !r.NotificationSent && r.ReleaseDate <= today)
                .ToListAsync(cancellationToken);

            foreach (var reminder in due)
            {
                if (reminder.ReleaseDate.Date < today)
                {
                    reminder.NotificationSent = true;
                    continue;
                }

                await notifier.NotifyAsync(
                    [reminder.UserId],
                    "Out today!",
                    ReleaseMessage(reminder),
                    new Dictionary<string, string>
                    {
                        ["type"] = "reminder",
                        ["tmdbId"] = reminder.TmdbId.ToString(),
                        ["mediaType"] = reminder.MediaType.ToString()
                    },
                    cancellationToken);

                reminder.NotificationSent = true;
            }

            if (due.Count > 0)
                await db.SaveChangesAsync(cancellationToken);

            return due.Count(r => r.ReleaseDate.Date == today);
        }

        private static string ReleaseMessage(Reminder reminder)
        {
            if (reminder.MediaType == ReminderMediaType.Series)
                return $"New series: '{reminder.Title}' starts today. Enjoy watching!";

            if (reminder.MediaType != ReminderMediaType.Episode)
                return $"'{reminder.Title}' is out today. Enjoy watching!";

            var name = string.IsNullOrWhiteSpace(reminder.EpisodeTitle) ? string.Empty : $" ({reminder.EpisodeTitle})";
            return $"New episode: '{reminder.Title}', S{reminder.SeasonNumber}E{reminder.EpisodeNumber}{name} is out today.";
        }

        private static ReminderResponse ToResponse(Reminder r) => new()
        {
            Id = r.Id,
            TmdbId = r.TmdbId,
            MediaType = r.MediaType,
            SeasonNumber = r.SeasonNumber,
            EpisodeNumber = r.EpisodeNumber,
            EpisodeTitle = r.EpisodeTitle,
            Title = r.Title,
            PosterUrl = r.PosterUrl,
            ReleaseDate = r.ReleaseDate,
            DaysUntilRelease = Math.Max((r.ReleaseDate.Date - DateTime.UtcNow.Date).Days, 0),
            NotificationSent = r.NotificationSent
        };
    }
}
