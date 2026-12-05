using CineAboutApp.Interfaces.Controller;
using CineAboutApp.Services.General;
using CineAboutApp.Interfaces.General;
using CineAboutApp.Model;
using CineAboutApp.Models.Enums;
using CineAboutApp.Models.Requests.Quiz;
using CineAboutApp.Models.Responses;
using CineAboutApp.Models.SearchObjects;
using CineAboutApp.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.Controller
{
    public class QuizService(ApplicationDbContext db, IIdentityService identity, TimeProvider? clock = null) : IQuizService
    {
        public const int SecondsPerQuestion = 20;
        public const int NetworkToleranceSeconds = 2;
        private const int DailyQuestionCount = 5;
        private const int BasePoints = 100;
        private const int MaxSpeedBonus = 50;

        private DateTime Now => (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;

        public async Task<QuizStateResponse> StartDailyAsync(CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();
            var today = Now.Date;

            var todaysSessions = await db.QuizSessions
                .Where(s => s.UserId == userId && s.Mode == QuizMode.Daily && s.PlayedAt >= today)
                .OrderByDescending(s => s.PlayedAt)
                .ToListAsync(cancellationToken);

            if (todaysSessions.Any(s => s.IsCompleted))
                throw new BusinessException("You have already played today's daily quiz. Come back tomorrow for a new one.");

            var open = todaysSessions.FirstOrDefault();
            if (open != null)
                return await ResumeAsync(open.Id, cancellationToken);

            var allIds = await db.QuizQuestions.AsNoTracking().OrderBy(q => q.Id).Select(q => q.Id).ToListAsync(cancellationToken);
            if (allIds.Count == 0)
                throw new BusinessException("There are no quiz questions available right now.");

            var random = new Random(today.Year * 10000 + today.Month * 100 + today.Day);
            var picked = allIds.OrderBy(_ => random.Next()).Take(DailyQuestionCount).ToList();

            return await CreateSessionAsync(userId, QuizMode.Daily, picked, cancellationToken);
        }

        public async Task<QuizStateResponse> StartFreeAsync(FreeQuizRequest request, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();

            var query = db.QuizQuestions.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(request.Category))
            {
                var category = request.Category.Trim().ToLower();
                query = query.Where(q => q.Category!.Name.ToLower() == category);
            }

            if (request.Difficulty.HasValue)
                query = query.Where(q => q.Difficulty == request.Difficulty.Value);

            var picked = await query
                .OrderBy(_ => Guid.NewGuid())
                .Take(request.Count)
                .Select(q => q.Id)
                .ToListAsync(cancellationToken);

            if (picked.Count == 0)
                throw new BusinessException("Nema pitanja za odabranu kategoriju i težinu.");

            return await CreateSessionAsync(userId, QuizMode.Free, picked, cancellationToken);
        }

        private async Task<QuizStateResponse> CreateSessionAsync(
            int userId, QuizMode mode, List<int> questionIds, CancellationToken ct)
        {
            var now = Now;
            var session = new QuizSession
            {
                UserId = userId,
                Mode = mode,
                PlayedAt = now,
                Score = 0,
                IsCompleted = false
            };

            foreach (var questionId in questionIds)
                session.QuizSessionAnswers.Add(new QuizSessionAnswer { QuizQuestionId = questionId, SelectedOption = string.Empty });

            var first = session.QuizSessionAnswers.First();
            first.StartedAt = now;
            first.DeadlineAt = now.AddSeconds(SecondsPerQuestion);

            db.QuizSessions.Add(session);
            await db.SaveChangesAsync(ct);

            return await BuildStateAsync(session.Id, ct);
        }

        private async Task<QuizStateResponse> ResumeAsync(int sessionId, CancellationToken ct)
        {
            var current = await db.QuizSessionAnswers.AsNoTracking()
                .Include(a => a.QuizQuestion)
                .Where(a => a.QuizSessionId == sessionId && a.AnsweredAt == null)
                .OrderBy(a => a.Id)
                .FirstAsync(ct);

            int? expired = null;
            if (current.StartedAt == null)
            {
                await StartQuestionAsync(current.Id, ct);
            }
            else if (Now >= current.DeadlineAt)
            {
                expired = await db.QuizSessionAnswers.CountAsync(a => a.QuizSessionId == sessionId && a.Id <= current.Id, ct);
                await RecordAnswerAsync(sessionId, current, string.Empty, ct);
            }

            var state = await BuildStateAsync(sessionId, ct);
            state.Resumed = true;
            state.ExpiredQuestionNumber = expired;
            return state;
        }

        public async Task<QuizStateResponse> AnswerAsync(int sessionId, QuizAnswerRequest request, CancellationToken cancellationToken = default)
        {
            var userId = identity.GetCurrentUserId();

            var session = await db.QuizSessions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Quiz session", sessionId);

            var answer = await db.QuizSessionAnswers.AsNoTracking()
                .Include(a => a.QuizQuestion)
                .FirstOrDefaultAsync(a => a.QuizSessionId == sessionId && a.QuizQuestionId == request.QuestionId, cancellationToken)
                ?? throw new BusinessException("The answer refers to a question that is not part of this quiz.");

            if (answer.AnsweredAt == null)
            {
                if (session.IsCompleted)
                    throw new BusinessException("This quiz has already been submitted.");
                if (answer.StartedAt == null)
                    throw new BusinessException("This question is not up yet.");

                var option = (request.SelectedOption ?? string.Empty).Trim().ToUpperInvariant();
                await RecordAnswerAsync(sessionId, answer, option, cancellationToken);
            }

            return await BuildStateAsync(sessionId, cancellationToken);
        }

        private async Task RecordAnswerAsync(int sessionId, QuizSessionAnswer answer, string option, CancellationToken ct)
        {
            var now = Now;
            var seconds = Math.Clamp((now - answer.StartedAt!.Value).TotalSeconds, 0, SecondsPerQuestion);
            var inTime = now <= answer.DeadlineAt!.Value.AddSeconds(NetworkToleranceSeconds);
            var correct = inTime && option.Length > 0
                && string.Equals(option, answer.QuizQuestion.CorrectOption, StringComparison.OrdinalIgnoreCase);

            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var recorded = await db.QuizSessionAnswers
                .Where(a => a.Id == answer.Id && a.AnsweredAt == null)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(a => a.AnsweredAt, now)
                    .SetProperty(a => a.SelectedOption, option)
                    .SetProperty(a => a.IsCorrect, correct)
                    .SetProperty(a => a.ResponseSeconds, seconds), ct);
            if (recorded == 0)
                return;

            var nextId = await db.QuizSessionAnswers
                .Where(a => a.QuizSessionId == sessionId && a.AnsweredAt == null)
                .OrderBy(a => a.Id)
                .Select(a => (int?)a.Id)
                .FirstOrDefaultAsync(ct);

            if (nextId != null)
                await StartQuestionAsync(nextId.Value, ct);
            else
                await CompleteAsync(sessionId, ct);

            await transaction.CommitAsync(ct);
        }

        private Task<int> StartQuestionAsync(int answerId, CancellationToken ct)
        {
            var startedAt = Now;
            var deadline = startedAt.AddSeconds(SecondsPerQuestion);
            return db.QuizSessionAnswers
                .Where(a => a.Id == answerId && a.StartedAt == null)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(a => a.StartedAt, startedAt)
                    .SetProperty(a => a.DeadlineAt, deadline), ct);
        }

        private async Task CompleteAsync(int sessionId, CancellationToken ct)
        {
            var session = await db.QuizSessions.FirstAsync(s => s.Id == sessionId, ct);
            var answers = await db.QuizSessionAnswers.AsNoTracking()
                .Where(a => a.QuizSessionId == sessionId)
                .ToListAsync(ct);

            session.Score = answers.Sum(Points);
            session.IsCompleted = true;

            if (session.Mode == QuizMode.Daily)
                await UpdateStreakAsync(session.UserId, ct);

            await db.SaveChangesAsync(ct);
        }

        private static int Points(QuizSessionAnswer answer) => answer.IsCorrect
            ? BasePoints + (int)Math.Round(MaxSpeedBonus * (1 - Math.Clamp(answer.ResponseSeconds, 0, SecondsPerQuestion) / SecondsPerQuestion))
            : 0;

        private async Task<QuizStateResponse> BuildStateAsync(int sessionId, CancellationToken ct)
        {
            var session = await db.QuizSessions.AsNoTracking().FirstAsync(s => s.Id == sessionId, ct);
            var answers = await db.QuizSessionAnswers.AsNoTracking()
                .Include(a => a.QuizQuestion).ThenInclude(q => q.Category)
                .Where(a => a.QuizSessionId == sessionId)
                .OrderBy(a => a.Id)
                .ToListAsync(ct);

            var state = new QuizStateResponse
            {
                SessionId = session.Id,
                Mode = session.Mode,
                SecondsPerQuestion = SecondsPerQuestion,
                QuestionCount = answers.Count,
                QuestionNumber = answers.Count
            };

            if (session.IsCompleted)
            {
                var streak = await db.Streaks.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == session.UserId, ct);
                state.Result = new QuizResultResponse
                {
                    SessionId = session.Id,
                    Score = session.Score,
                    CorrectCount = answers.Count(a => a.IsCorrect),
                    QuestionCount = answers.Count,
                    CurrentStreak = EffectiveStreak(streak),
                    Answers = answers.Select(a => new QuizAnswerResultResponse
                    {
                        QuestionId = a.QuizQuestionId,
                        Text = a.QuizQuestion.Text,
                        OptionA = a.QuizQuestion.OptionA,
                        OptionB = a.QuizQuestion.OptionB,
                        OptionC = a.QuizQuestion.OptionC,
                        OptionD = a.QuizQuestion.OptionD,
                        SelectedOption = a.SelectedOption,
                        IsCorrect = a.IsCorrect,
                        CorrectOption = a.QuizQuestion.CorrectOption,
                        Points = Points(a)
                    }).ToList()
                };
                return state;
            }

            var index = answers.FindIndex(a => a.AnsweredAt == null);
            var current = answers[index];
            state.QuestionNumber = index + 1;
            state.RemainingSeconds = Math.Max(0, (current.DeadlineAt!.Value - Now).TotalSeconds);
            state.Question = new QuizPlayQuestionResponse
            {
                QuestionId = current.QuizQuestionId,
                Text = current.QuizQuestion.Text,
                OptionA = current.QuizQuestion.OptionA,
                OptionB = current.QuizQuestion.OptionB,
                OptionC = current.QuizQuestion.OptionC,
                OptionD = current.QuizQuestion.OptionD,
                Category = current.QuizQuestion.Category?.Name ?? string.Empty,
                Difficulty = current.QuizQuestion.Difficulty
            };
            return state;
        }

        private async Task UpdateStreakAsync(int userId, CancellationToken ct)
        {
            var today = Now.Date;
            var streak = await db.Streaks.FirstOrDefaultAsync(s => s.UserId == userId, ct);

            if (streak == null)
            {
                db.Streaks.Add(new Streak { UserId = userId, CurrentStreak = 1, LongestStreak = 1, LastPlayedDate = today });
                return;
            }

            var last = streak.LastPlayedDate.Date;
            if (last == today)
                return;

            streak.CurrentStreak = last == today.AddDays(-1) ? streak.CurrentStreak + 1 : 1;
            streak.LongestStreak = Math.Max(streak.LongestStreak, streak.CurrentStreak);
            streak.LastPlayedDate = today;
        }

        private static int EffectiveStreak(Streak? streak) => StreakRules.Effective(streak);

        private static int CompetitionRank(int usersWithHigherScore) => usersWithHigherScore + 1;

        public async Task<StreakResponse> GetStreakAsync(int? userId, CancellationToken cancellationToken = default)
        {
            var currentUserId = identity.GetCurrentUserId();
            var targetId = userId ?? currentUserId;

            if (targetId != currentUserId && !identity.IsAdmin())
            {
                var isPublic = await db.UserProfiles.AsNoTracking()
                    .Where(p => p.UserId == targetId)
                    .Select(p => (bool?)p.IsProfilePublic)
                    .FirstOrDefaultAsync(cancellationToken);
                if (isPublic != true)
                    throw new NotFoundException("Profile not found or is private.");
            }

            var streak = await db.Streaks.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == targetId, cancellationToken);
            return new StreakResponse
            {
                CurrentStreak = EffectiveStreak(streak),
                LongestStreak = streak?.LongestStreak ?? 0,
                PlayedToday = streak != null && streak.LastPlayedDate.Date == DateTime.UtcNow.Date
            };
        }

        public async Task<LeaderboardResponse> GetLeaderboardAsync(
            LeaderboardPeriod period, int count, CancellationToken cancellationToken = default)
        {
            count = Math.Clamp(count, 1, 100);
            var today = DateTime.UtcNow.Date;
            var from = period switch
            {
                LeaderboardPeriod.Daily => today,
                LeaderboardPeriod.Weekly => today.AddDays(-6),
                _ => DateTime.MinValue
            };

            var totals = db.QuizSessions.AsNoTracking()
                .Where(s => s.IsCompleted && s.PlayedAt >= from && s.User.IsActive)
                .GroupBy(s => s.UserId)
                .Select(g => new { UserId = g.Key, Total = g.Sum(s => s.Score), Sessions = g.Count() });

            var top = await totals
                .OrderByDescending(t => t.Total)
                .ThenBy(t => t.UserId)
                .Take(count)
                .ToListAsync(cancellationToken);

            if (top.Count == count)
            {
                var lastTotal = top[^1].Total;
                var shown = top.Select(t => t.UserId).ToHashSet();
                var tiedAtLimit = await totals
                    .Where(t => t.Total == lastTotal)
                    .OrderBy(t => t.UserId)
                    .ToListAsync(cancellationToken);
                top.AddRange(tiedAtLimit.Where(t => !shown.Contains(t.UserId)));
            }

            var currentUserId = identity.GetCurrentUserIdNullable();
            var userIds = top.Select(t => t.UserId).ToList();
            if (currentUserId != null)
                userIds.Add(currentUserId.Value);

            var users = await db.MyAppUsers.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    Image = u.UserProfile != null ? u.UserProfile.ProfileImageUrl : null,
                    u.Streak
                })
                .ToListAsync(cancellationToken);
            var userMap = users.ToDictionary(u => u.Id);

            LeaderboardEntryResponse ToEntry(int rank, int userId, int total, int sessions) => new()
            {
                Rank = rank,
                UserId = userId,
                Username = userMap[userId].Username,
                ProfileImageUrl = userMap[userId].Image,
                TotalScore = total,
                SessionsPlayed = sessions,
                CurrentStreak = EffectiveStreak(userMap[userId].Streak)
            };

            var response = new LeaderboardResponse
            {
                Entries = top.Select(t => ToEntry(CompetitionRank(top.Count(o => o.Total > t.Total)), t.UserId, t.Total, t.Sessions)).ToList()
            };

            if (currentUserId != null)
            {
                var mine = await totals.FirstOrDefaultAsync(t => t.UserId == currentUserId, cancellationToken);
                if (mine != null)
                {
                    var better = await totals.CountAsync(t => t.Total > mine.Total, cancellationToken);
                    response.Me = ToEntry(CompetitionRank(better), mine.UserId, mine.Total, mine.Sessions);
                }
            }

            return response;
        }

        public async Task<List<string>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        {
            return await db.QuizCategories.AsNoTracking()
                .Where(c => c.Questions.Any())
                .OrderBy(c => c.Name)
                .Select(c => c.Name)
                .ToListAsync(cancellationToken);
        }
    }
}
