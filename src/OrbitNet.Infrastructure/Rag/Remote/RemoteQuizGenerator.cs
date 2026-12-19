using OrbitNet.Core.Quiz;

namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>
/// Quiz üretimini Python servisine (<c>POST /quiz</c>) devreder. Üretimi yapmaz;
/// yalnızca dönen soruların sözleşmeye uyduğunu doğrular.
/// </summary>
internal sealed class RemoteQuizGenerator(RemoteRagClient client) : IQuizGenerator
{
    internal const int OptionCount = 4;

    public async Task<IReadOnlyList<QuizQuestionDraft>> GenerateAsync(QuizRequest request, CancellationToken ct)
    {
        var sources = (request.Sources ?? []).Select(s => new RemoteQuizSource(s.Url, s.Anchor)).ToList();
        var response = await client.QuizAsync(new RemoteQuizRequest(request.ChapterSlug, sources, request.QuestionCount), ct);
        return Validate(response, request.QuestionCount);
    }

    internal static IReadOnlyList<QuizQuestionDraft> Validate(RemoteQuizResponse response, int expectedCount)
    {
        var questions = response.Questions ?? [];
        if (questions.Count != expectedCount)
        {
            throw new RemoteRagException($"Python {expectedCount} soru yerine {questions.Count} soru döndürdü.");
        }

        var drafts = new List<QuizQuestionDraft>(questions.Count);
        foreach (var (q, i) in questions.Select((q, i) => (q, i + 1)))
        {
            if (q.Options is not { Count: OptionCount } options || options.Any(string.IsNullOrWhiteSpace))
            {
                throw new RemoteRagException($"Soru {i}: tam {OptionCount} dolu seçenek olmalı.");
            }

            if (q.CorrectIndex < 0 || q.CorrectIndex >= OptionCount)
            {
                throw new RemoteRagException($"Soru {i}: correctIndex 0..{OptionCount - 1} aralığında olmalı.");
            }

            if (string.IsNullOrWhiteSpace(q.Question) || string.IsNullOrWhiteSpace(q.Explanation)
                || string.IsNullOrWhiteSpace(q.SourceQuote) || string.IsNullOrWhiteSpace(q.ChunkId))
            {
                throw new RemoteRagException($"Soru {i}: soru, açıklama, alıntı ve chunkId dolu olmalı.");
            }

            drafts.Add(new QuizQuestionDraft(q.Question, options, q.CorrectIndex, q.Explanation, q.SourceQuote, q.ChunkId));
        }

        return drafts;
    }
}
