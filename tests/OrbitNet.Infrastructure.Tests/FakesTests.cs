using OrbitNet.Core.Quiz;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Fakes;

namespace OrbitNet.Infrastructure.Tests;

public class FakesTests
{
    private static readonly RagQuery Query = new("DbContext nedir?", [], "10", null, "beginner");

    [Fact]
    public async Task FakePipeline_StreamsCitedAnswer()
    {
        var pipeline = new RagPipeline(
            new FakeQueryRewriter(), new FakeRetriever(), new PassThroughReranker(),
            new FakeContextBuilder(), new FakeAnswerGenerator(TimeSpan.Zero));

        var events = new List<RagEvent>();
        await foreach (var e in pipeline.AskAsync(Query, CancellationToken.None))
        {
            events.Add(e);
        }

        var citations = Assert.IsType<CitationsEvent>(events[0]).Citations;
        Assert.Equal(4, citations.Count);
        Assert.All(citations, c => Assert.StartsWith("https://learn.microsoft.com/", c.Url));
        Assert.All(citations, c => Assert.Matches("^[0-9a-f]{32}$", c.ChunkId));
        Assert.IsType<DoneEvent>(events[^1]);

        var answer = string.Concat(events.OfType<DeltaEvent>().Select(d => d.Text));
        Assert.Contains("[1]", answer);
        Assert.Contains("[2]", answer);
        Assert.Contains("```csharp", answer);
    }

    [Fact]
    public async Task FakeQuizGenerator_ReturnsFiveValidQuestions()
    {
        var questions = await new FakeQuizGenerator().GenerateAsync(new QuizRequest("ef-core", 5), CancellationToken.None);

        Assert.Equal(5, questions.Count);
        Assert.All(questions, q => Assert.InRange(q.CorrectIndex, 0, q.Options.Count - 1));
    }
}
