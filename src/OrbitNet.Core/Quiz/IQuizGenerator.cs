namespace OrbitNet.Core.Quiz;

public interface IQuizGenerator
{
    Task<IReadOnlyList<QuizQuestionDraft>> GenerateAsync(QuizRequest request, CancellationToken ct);
}
