namespace OrbitNet.Core.Quiz;

public sealed record QuizQuestionDraft(
    string Question,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation,
    string SourceQuote,
    string ChunkId);
