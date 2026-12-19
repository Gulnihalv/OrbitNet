namespace OrbitNet.Api;

public sealed class QuizOptions
{
    public const string SectionName = "Quiz";

    public const int QuestionCount = 5;

    /// <summary>Quiz'i geçmek için gereken en az doğru cevap sayısı.</summary>
    public int PassScore { get; set; } = 3;

    internal Contracts.QuizRules ToRules() =>
        new(QuestionCount, PassScore, Endpoints.QuizzesEndpoints.PointsPerCorrectAnswer);
}
