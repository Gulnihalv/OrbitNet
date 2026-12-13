using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class FeedbackEndpoints
{
    private const int MaxReasonLength = 100;
    private const int MaxCommentLength = 2000;

    public static IEndpointRouteBuilder MapFeedbackEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/messages").WithTags("Feedback");
        group.MapPost("/{id:guid}/feedback", CreateAsync)
            .WithName("CreateFeedback")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> CreateAsync(
        Guid id, FeedbackRequest request, ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
    {
        if (request.Rating is not (1 or -1)
            || request.Reason?.Length > MaxReasonLength
            || request.Comment?.Length > MaxCommentLength)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["feedback"] =
                [
                    $"rating 1 ya da -1 olmalı; reason en fazla {MaxReasonLength}, comment en fazla {MaxCommentLength} karakter.",
                ],
            });
        }

        var conversationId = await db.Messages
            .Where(m => m.Id == id && m.Role == "assistant")
            .Select(m => (Guid?)m.ConversationId)
            .SingleOrDefaultAsync(ct);
        if (conversationId is null
            || await ChatEndpoints.FindAccessibleAsync(db, conversationId.Value, user.GetUserId(), ct) is null)
        {
            return TypedResults.Problem(title: "Mesaj bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        db.Feedback.Add(new Feedback
        {
            MessageId = id,
            Rating = request.Rating,
            Reason = request.Reason,
            Comment = request.Comment,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
