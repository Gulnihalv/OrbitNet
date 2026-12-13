using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

/// <summary>Boşluk doldurma alıştırması. <c>Code</c> içinde tam olarak bir <see cref="Blank"/> vardır.</summary>
public sealed record TaskExercise(
    string Prompt,
    string Code,
    IReadOnlyList<string> AcceptedAnswers,
    IReadOnlyList<string> Hints,
    string Solution)
{
    public const string Blank = "{{_}}";

    public JsonElement ToJson() => JsonSerializer.SerializeToElement(this, JsonSerializerOptions.Web);

    public static TaskExercise FromJson(JsonElement json) =>
        json.Deserialize<TaskExercise>(JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Alıştırma verisi okunamadı.");
}
