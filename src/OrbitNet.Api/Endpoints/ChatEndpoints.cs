using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Chat;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Limits;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class ChatEndpoints
{
    private const int MaxMessageLength = 4000;
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;
    private const int TitleLength = 60;

    /// <summary>Tasarım dokümanı: sorgu yeniden yazma adımına son 3 tur verilir.</summary>
    private const int HistoryMessageCount = 6;

    private const string DefaultVersion = "net10";
    private const string DefaultLevel = "intermediate";

    /// <summary>Geçmişten okunan atıflarda kaynak özetinin uzunluğu.</summary>
    private const int SnippetLength = 160;

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Chat");
        group.MapPost("/chat", AskAsync)
            .WithName("Chat")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        group.MapGet("/conversations", ListConversationsAsync)
            .WithName("ListConversations")
            .RequireAuthorization()
            .Produces<IReadOnlyList<ConversationSummary>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("/conversations/{id:guid}", GetConversationAsync)
            .WithName("GetConversation")
            .Produces<ConversationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> AskAsync(
        ChatRequest request,
        HttpContext http,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        ChatStream stream,
        UsageLimiter limiter,
        BudgetGuard budget,
        AnonymousIdentity anonymous,
        DayWindow day,
        CancellationToken ct)
    {
        var question = request.Message?.Trim();
        if (string.IsNullOrEmpty(question) || question.Length > MaxMessageLength)
        {
            return Invalid("message", $"Mesaj boş olamaz ve en fazla {MaxMessageLength} karakter olabilir.");
        }

        int? chapterId = null;
        if (!string.IsNullOrWhiteSpace(request.ChapterId))
        {
            chapterId = await db.Chapters
                .Where(c => c.Slug == request.ChapterId)
                .Select(c => (int?)c.Id)
                .SingleOrDefaultAsync(ct);
            if (chapterId is null)
            {
                return Invalid("chapterId", "Böyle bir bölüm yok.");
            }
        }

        var userId = user.GetUserId();
        if (request.ConversationId is { } requested
            && await FindAccessibleAsync(db, requested, userId, ct) is null)
        {
            return ConversationNotFound();
        }

        // Kota ve bütçe, hiçbir şey kaydedilmeden önce denetlenir; 404 ve 400 hak harcamaz.
        if (await budget.IsExhaustedAsync(ct))
        {
            http.Response.Headers.RetryAfter = day.SecondsUntilReset().ToString(CultureInfo.InvariantCulture);
            return TypedResults.Problem(
                title: "Bugünkü toplam soru kapasitesi doldu. Yarın tekrar dene.",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?> { ["code"] = "daily_budget" });
        }

        if (await limiter.TryConsumeAsync(http, user, UsageLimiter.QuestionKind, ct) is null)
        {
            http.Response.Headers.RetryAfter = day.SecondsUntilReset().ToString(CultureInfo.InvariantCulture);
            return TypedResults.Problem(
                title: "Bugünkü soru hakkın doldu.",
                statusCode: StatusCodes.Status429TooManyRequests,
                extensions: new Dictionary<string, object?> { ["code"] = "daily_limit" });
        }

        var history = new List<ChatTurn>();
        Guid conversationId;

        if (request.ConversationId is { } existing)
        {
            conversationId = existing;
            history = await db.Messages
                .Where(m => m.ConversationId == existing && m.Content != "" && m.IsComplete)
                .OrderByDescending(m => m.CreatedAt)
                .Take(HistoryMessageCount)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new ChatTurn(m.Role, m.Content))
                .ToListAsync(ct);
        }
        else
        {
            conversationId = Guid.NewGuid();
            db.Conversations.Add(new Conversation
            {
                Id = conversationId,
                UserId = userId,
                // Giriş yapılınca bu sohbet kullanıcıya bağlanır.
                AnonId = userId is null ? anonymous.GetOrCreate(http) : null,
                ChapterId = chapterId,
                CreatedAt = DateTimeOffset.UtcNow,
            });
        }

        var userMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Role = "user",
            Content = question,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Messages.Add(userMessage);
        await db.SaveChangesAsync(ct);

        var query = new RagQuery(
            question,
            history,
            string.IsNullOrWhiteSpace(request.Version) ? DefaultVersion : request.Version,
            chapterId is null ? null : request.ChapterId,
            string.IsNullOrWhiteSpace(request.Level) ? DefaultLevel : request.Level);

        return TypedResults.ServerSentEvents(stream.StreamAsync(query, userMessage, Guid.NewGuid(), ct));
    }

    /// <summary>En yeni önce. Sonraki sayfa için son öğenin <c>createdAt</c> değeri <c>before</c> olarak verilir.</summary>
    private static async Task<IResult> ListConversationsAsync(
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        CancellationToken ct,
        DateTimeOffset? before = null,
        int limit = DefaultPageSize)
    {
        var userId = user.GetUserId();
        var conversations = db.Conversations.Where(c => c.UserId == userId);
        if (before is { } cursor)
        {
            // timestamptz parametresi yalnızca UTC kabul eder.
            var utc = cursor.ToUniversalTime();
            conversations = conversations.Where(c => c.CreatedAt < utc);
        }

        var page = await conversations
            .OrderByDescending(c => c.CreatedAt)
            .Take(Math.Clamp(limit, 1, MaxPageSize))
            .Select(c => new
            {
                c.Id,
                c.CreatedAt,
                ChapterSlug = db.Chapters.Where(ch => ch.Id == c.ChapterId).Select(ch => ch.Slug).FirstOrDefault(),
                FirstQuestion = db.Messages
                    .Where(m => m.ConversationId == c.Id && m.Role == "user")
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => m.Content)
                    .FirstOrDefault(),
                LastMessageAt = db.Messages
                    .Where(m => m.ConversationId == c.Id)
                    .Max(m => (DateTimeOffset?)m.CreatedAt),
            })
            .ToListAsync(ct);

        return TypedResults.Ok(page
            .Select(c => new ConversationSummary(
                c.Id, c.ChapterSlug, Title(c.FirstQuestion), c.CreatedAt, c.LastMessageAt ?? c.CreatedAt))
            .ToList());
    }

    private static async Task<IResult> GetConversationAsync(
        Guid id, ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
    {
        if (await FindAccessibleAsync(db, id, user.GetUserId(), ct) is not { } conversation)
        {
            return ConversationNotFound();
        }

        var chapterSlug = await db.Chapters
            .Where(c => c.Id == conversation.ChapterId)
            .Select(c => c.Slug)
            .SingleOrDefaultAsync(ct);

        var messages = await db.Messages
            .Where(m => m.ConversationId == id)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        var citations = await db.MessageCitations
            .Where(mc => db.Messages.Any(m => m.Id == mc.MessageId && m.ConversationId == id))
            .Join(
                db.Chunks,
                mc => new { mc.IndexVersion, mc.ChunkId },
                c => new { c.IndexVersion, c.ChunkId },
                (mc, c) => new { mc.MessageId, mc.Rank, c.ChunkId, c.Title, c.HeadingPath, c.Url, c.Content })
            .ToListAsync(ct);
        var byMessage = citations.ToLookup(c => c.MessageId);

        return TypedResults.Ok(new ConversationResponse(
            conversation.Id,
            chapterSlug,
            conversation.CreatedAt,
            [.. messages.Select(m => new MessageResponse(
                m.Id,
                m.Role,
                m.Content,
                m.CreatedAt,
                m.IsComplete,
                [.. byMessage[m.Id]
                    .OrderBy(c => c.Rank)
                    .Select(c => new Citation(c.Rank, c.ChunkId, c.Title, c.HeadingPath, c.Url, Snippet(c.Content)))]))]));
    }

    /// <summary>
    /// Bir kullanıcıya ait sohbet yalnızca ona açıktır. Girişsiz sohbetlerin sahibi,
    /// tahmin edilemeyen kimliği bilen kişidir.
    /// </summary>
    internal static Task<Conversation?> FindAccessibleAsync(
        OrbitNetDbContext db, Guid conversationId, Guid? userId, CancellationToken ct) =>
        db.Conversations.SingleOrDefaultAsync(
            c => c.Id == conversationId && (c.UserId == null || c.UserId == userId), ct);

    /// <summary>Emoji gibi iki <c>char</c>'lık karakterler ortadan bölünmez.</summary>
    private static string Title(string? question)
    {
        if (question is null || question.Length <= TitleLength)
        {
            return question ?? string.Empty;
        }

        var length = char.IsHighSurrogate(question[TitleLength - 1]) ? TitleLength - 1 : TitleLength;
        return question[..length];
    }

    private static string Snippet(string content) =>
        content.Length <= SnippetLength ? content : content[..SnippetLength].TrimEnd() + "…";

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static ProblemHttpResult ConversationNotFound() =>
        TypedResults.Problem(title: "Sohbet bulunamadı.", statusCode: StatusCodes.Status404NotFound);
}
