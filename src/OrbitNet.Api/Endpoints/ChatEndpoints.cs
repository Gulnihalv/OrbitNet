using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Chat;
using OrbitNet.Api.Contracts;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class ChatEndpoints
{
    private const int MaxMessageLength = 4000;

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
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/conversations/{id:guid}", GetConversationAsync)
            .WithName("GetConversation")
            .Produces<ConversationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> AskAsync(
        ChatRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        ChatStream stream,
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
        var history = new List<ChatTurn>();
        Guid conversationId;

        if (request.ConversationId is { } requested)
        {
            if (await FindAccessibleAsync(db, requested, userId, ct) is null)
            {
                return ConversationNotFound();
            }

            conversationId = requested;
            history = await db.Messages
                .Where(m => m.ConversationId == requested && m.Content != "")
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

    private static string Snippet(string content) =>
        content.Length <= SnippetLength ? content : content[..SnippetLength].TrimEnd() + "…";

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static ProblemHttpResult ConversationNotFound() =>
        TypedResults.Problem(title: "Sohbet bulunamadı.", statusCode: StatusCodes.Status404NotFound);
}
