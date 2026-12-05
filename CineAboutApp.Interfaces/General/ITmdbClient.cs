using CineAboutApp.Models.Enums;

namespace CineAboutApp.Interfaces.General
{
    public record TmdbTitle(
        int Id,
        string Title,
        string Overview,
        string PosterUrl,
        DateTime ReleaseDate,
        ReminderMediaType MediaType = ReminderMediaType.Movie,
        int? SeasonNumber = null,
        int? EpisodeNumber = null,
        string? EpisodeTitle = null);

    public interface ITmdbClient
    {
        Task<IReadOnlyList<TmdbTitle>> GetUpcomingAsync(ReminderMediaType type, CancellationToken cancellationToken = default);

        Task<TmdbTitle?> GetTitleAsync(int tmdbId, ReminderMediaType type, CancellationToken cancellationToken = default);

        Task<TmdbTitle?> GetEpisodeAsync(int seriesId, int seasonNumber, int episodeNumber, CancellationToken cancellationToken = default);
    }
}
