using CineAboutApp.Interfaces.General;
using CineAboutApp.Model;
using CineAboutApp.Models.Enums;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CineAboutApp.Services.General
{
    public class TmdbClient : ITmdbClient
    {
        public const string HttpClientName = "tmdb";

        private const string ImageBaseUrl = "https://image.tmdb.org/t/p/w500";
        private const int UpcomingPages = 2;
        private const int EpisodeSeriesLimit = 20;
        private static readonly TimeSpan UpcomingCacheDuration = TimeSpan.FromHours(6);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TmdbClient> _logger;
        private readonly string? _accessToken;

        public TmdbClient(
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<TmdbClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;
            _accessToken = configuration["Tmdb:AccessToken"];
        }

        public async Task<IReadOnlyList<TmdbTitle>> GetUpcomingAsync(ReminderMediaType type, CancellationToken cancellationToken = default)
        {
            var key = $"tmdb_upcoming_{type}";
            if (_cache.TryGetValue(key, out IReadOnlyList<TmdbTitle>? cached) && cached != null)
                return cached;

            var titles = type switch
            {
                ReminderMediaType.Series => await GetListAsync(
                    $"discover/tv?language=en-US&sort_by=popularity.desc&first_air_date.gte={DateTime.UtcNow:yyyy-MM-dd}",
                    ParseSeries, cancellationToken),
                ReminderMediaType.Episode => await GetNextEpisodesAsync(cancellationToken),
                _ => await GetListAsync("movie/upcoming?language=en-US", ParseMovie, cancellationToken)
            };

            var unique = titles.GroupBy(t => t.Id).Select(g => g.First()).OrderBy(t => t.ReleaseDate).ToList();
            _cache.Set(key, (IReadOnlyList<TmdbTitle>)unique, UpcomingCacheDuration);
            return unique;
        }

        public async Task<TmdbTitle?> GetTitleAsync(int tmdbId, ReminderMediaType type, CancellationToken cancellationToken = default)
        {
            var series = type != ReminderMediaType.Movie;
            using var document = await GetJsonAsync($"{(series ? "tv" : "movie")}/{tmdbId}?language=en-US", cancellationToken);
            if (document == null)
                return null;

            if (type == ReminderMediaType.Episode)
                return ParseNextEpisode(document.RootElement);

            return series ? ParseSeries(document.RootElement) : ParseMovie(document.RootElement);
        }

        public async Task<TmdbTitle?> GetEpisodeAsync(int seriesId, int seasonNumber, int episodeNumber, CancellationToken cancellationToken = default)
        {
            using var series = await GetJsonAsync($"tv/{seriesId}?language=en-US", cancellationToken);
            if (series == null)
                return null;

            using var episode = await GetJsonAsync(
                $"tv/{seriesId}/season/{seasonNumber}/episode/{episodeNumber}?language=en-US", cancellationToken);
            return episode == null ? null : ParseEpisode(series.RootElement, episode.RootElement);
        }

        private async Task<List<TmdbTitle>> GetListAsync(string url, Func<JsonElement, TmdbTitle?> parse, CancellationToken ct)
        {
            var titles = new List<TmdbTitle>();
            for (var page = 1; page <= UpcomingPages; page++)
            {
                using var document = await GetJsonAsync($"{url}&page={page}", ct);
                if (document == null || !document.RootElement.TryGetProperty("results", out var results))
                    break;

                titles.AddRange(results.EnumerateArray().Select(parse).OfType<TmdbTitle>());
            }

            return titles;
        }

        private async Task<List<TmdbTitle>> GetNextEpisodesAsync(CancellationToken ct)
        {
            using var airing = await GetJsonAsync("tv/on_the_air?language=en-US&page=1", ct);
            if (airing == null || !airing.RootElement.TryGetProperty("results", out var results))
                return new List<TmdbTitle>();

            var ids = results.EnumerateArray()
                .Select(r => r.TryGetProperty("id", out var id) ? id.GetInt32() : 0)
                .Where(id => id > 0)
                .Take(EpisodeSeriesLimit)
                .ToList();

            var episodes = await Task.WhenAll(ids.Select(id => GetTitleAsync(id, ReminderMediaType.Episode, ct)));
            return episodes.OfType<TmdbTitle>().ToList();
        }

        private async Task<JsonDocument?> GetJsonAsync(string relativeUrl, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(_accessToken))
                throw new BusinessException("The TMDB integration is not configured (TMDB_ACCESS_TOKEN is missing).");

            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("TMDB request {Url} failed with status {Status}", relativeUrl, (int)response.StatusCode);
                throw new BusinessException("Upcoming titles are currently unavailable. Try again later.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }

        private static TmdbTitle? ParseMovie(JsonElement element) =>
            Parse(element, "title", "release_date", ReminderMediaType.Movie);

        private static TmdbTitle? ParseSeries(JsonElement element) =>
            Parse(element, "name", "first_air_date", ReminderMediaType.Series);

        private static TmdbTitle? ParseNextEpisode(JsonElement series) =>
            series.TryGetProperty("next_episode_to_air", out var next) && next.ValueKind == JsonValueKind.Object
                ? ParseEpisode(series, next)
                : null;

        private static TmdbTitle? ParseEpisode(JsonElement series, JsonElement episode)
        {
            if (!series.TryGetProperty("id", out var id)
                || !TryGetDate(episode, "air_date", out var airDate)
                || !episode.TryGetProperty("season_number", out var season)
                || !episode.TryGetProperty("episode_number", out var number))
            {
                return null;
            }

            var overview = Text(episode, "overview");
            return new TmdbTitle(
                id.GetInt32(),
                Text(series, "name"),
                overview.Length > 0 ? overview : Text(series, "overview"),
                Poster(series),
                airDate,
                ReminderMediaType.Episode,
                season.GetInt32(),
                number.GetInt32(),
                Text(episode, "name"));
        }

        private static TmdbTitle? Parse(JsonElement element, string titleProperty, string dateProperty, ReminderMediaType type)
        {
            if (!element.TryGetProperty("id", out var id) || !TryGetDate(element, dateProperty, out var release))
                return null;

            return new TmdbTitle(id.GetInt32(), Text(element, titleProperty), Text(element, "overview"), Poster(element), release, type);
        }

        private static bool TryGetDate(JsonElement element, string property, out DateTime date)
        {
            date = default;
            return element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
                && DateTime.TryParseExact(value.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out date);
        }

        private static string Text(JsonElement element, string property) =>
            element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? string.Empty
                : string.Empty;

        private static string Poster(JsonElement element)
        {
            var poster = Text(element, "poster_path");
            return poster.Length == 0 ? string.Empty : ImageBaseUrl + poster;
        }
    }
}
