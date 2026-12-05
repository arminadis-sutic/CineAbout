using CineAboutApp.Interfaces.Controller;
using CineAboutApp.Services.Database;
using CineAboutApp.Services.General;
using CineAboutApp.Model;
using CineAboutApp.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.Controller
{
    public class ExportService(
        ApplicationDbContext db,
        ReportPdfGenerator reportPdfGenerator) : IExportService
    {
        private const int MaxReportDays = 366;

        private static (DateTime Start, DateTime EndExclusive) ReportRange(DateTime startDate, DateTime endDate)
        {
            if (startDate == default || endDate == default)
            {
                throw new UserException("Start date and end date are required.");
            }

            if (startDate.Date > endDate.Date)
            {
                throw new UserException("Start date cannot be after the end date.");
            }

            if ((endDate.Date - startDate.Date).TotalDays + 1 > MaxReportDays)
            {
                throw new UserException($"A report can cover at most {MaxReportDays} days.");
            }

            return (startDate.Date, endDate.Date.AddDays(1));
        }

        public async Task<byte[]> GenerateCommunityActivityReportPdfAsync(
            DateTime startDate,
            DateTime endDate,
            CancellationToken ct = default)
        {
            var (start, endExclusive) = ReportRange(startDate, endDate);
            var dailyStats = await GetDailyActivityAsync(start, endExclusive, ct);

            return await reportPdfGenerator.GenerateCommunityActivityReportPdfAsync(start, endExclusive.AddDays(-1), dailyStats, ct);
        }

        public async Task<List<(DateTime Date, int NewRegistrations, int NewReviews, int NewThreads, int QuizSessions)>> GetDailyActivityAsync(
            DateTime start,
            DateTime endExclusive,
            CancellationToken ct = default)
        {
            var registrations = await db.MyAppUsers.AsNoTracking()
                .Where(u => u.RegistrationDate >= start && u.RegistrationDate < endExclusive)
                .GroupBy(u => u.RegistrationDate.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
            var reviews = await db.Reviews.AsNoTracking()
                .Where(r => r.CreatedAt >= start && r.CreatedAt < endExclusive)
                .GroupBy(r => r.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
            var threads = await db.Threads.AsNoTracking()
                .Where(t => t.CreatedAt >= start && t.CreatedAt < endExclusive)
                .GroupBy(t => t.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
            var quizSessions = await db.QuizSessions.AsNoTracking()
                .Where(q => q.IsCompleted && q.PlayedAt >= start && q.PlayedAt < endExclusive)
                .GroupBy(q => q.PlayedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);

            int Of(IEnumerable<(DateTime Day, int Count)> rows, DateTime day) => rows.Where(r => r.Day == day).Sum(r => r.Count);
            var reg = registrations.Select(r => (r.Day, r.Count)).ToList();
            var rev = reviews.Select(r => (r.Day, r.Count)).ToList();
            var thr = threads.Select(r => (r.Day, r.Count)).ToList();
            var qz = quizSessions.Select(r => (r.Day, r.Count)).ToList();

            var dailyStats = new List<(DateTime Date, int NewRegistrations, int NewReviews, int NewThreads, int QuizSessions)>();
            for (var day = start; day < endExclusive; day = day.AddDays(1))
            {
                dailyStats.Add((day, Of(reg, day), Of(rev, day), Of(thr, day), Of(qz, day)));
            }

            return dailyStats;
        }

        public async Task<byte[]> GenerateContentPopularityReportPdfAsync(
            DateTime startDate,
            DateTime endDate,
            CancellationToken ct = default)
        {
            var (start, endExclusive) = ReportRange(startDate, endDate);

            var topMovies = await GetTopContentAsync(start, endExclusive, ct);

            return await reportPdfGenerator.GenerateContentPopularityReportPdfAsync(start, endExclusive.AddDays(-1), topMovies, ct);
        }

        public async Task<List<ContentPopularityRow>> GetTopContentAsync(DateTime start, DateTime endExclusive, CancellationToken ct = default)
        {
            var ratings = await db.Reviews
                .Visible()
                .Where(r => r.CreatedAt >= start && r.CreatedAt < endExclusive)
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Count = g.Count(), Average = g.Average(r => (double)r.Rating) })
                .ToDictionaryAsync(x => x.MovieId, ct);

            var movies = await db.Movies.AsNoTracking()
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    WatchlistCount = m.WatchlistItems.Count(w => w.ListType == WatchlistType.Watchlist && w.AddedAt >= start && w.AddedAt < endExclusive),
                    InterestedCount = m.WatchlistItems.Count(w => w.ListType == WatchlistType.Interested && w.AddedAt >= start && w.AddedAt < endExclusive),
                    ThreadCount = m.Threads.Count(t => t.CreatedAt >= start && t.CreatedAt < endExclusive),
                })
                .ToListAsync(ct);

            return movies
                .Select(m =>
                {
                    var rating = ratings.GetValueOrDefault(m.Id);
                    return new ContentPopularityRow(m.Title, rating?.Count ?? 0, rating?.Average,
                        m.WatchlistCount, m.InterestedCount, m.ThreadCount);
                })
                .Where(m => m.TotalActivity > 0)
                .OrderByDescending(m => m.TotalActivity)
                .ThenBy(m => m.Title)
                .Take(10)
                .ToList();
        }
    }
}
