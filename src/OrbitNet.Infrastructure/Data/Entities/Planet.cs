using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrbitNet.Infrastructure.Data.Entities;

/// <summary>Bölümün gezegenini istemcide üreten parametreler; görselin kendisi saklanmaz.</summary>
public sealed record Planet(int Seed, PlanetPalette Palette)
{
    public JsonElement ToJson() => JsonSerializer.SerializeToElement(this, JsonSerializerOptions.Web);

    public static Planet FromJson(JsonElement json) =>
        json.Deserialize<Planet>(JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Gezegen verisi okunamadı.");
}

[JsonConverter(typeof(JsonStringEnumConverter<PlanetPalette>))]
public enum PlanetPalette
{
    [JsonStringEnumMemberName("verdant")]
    Verdant,

    [JsonStringEnumMemberName("desert")]
    Desert,

    [JsonStringEnumMemberName("ice")]
    Ice,

    [JsonStringEnumMemberName("ember")]
    Ember,

    [JsonStringEnumMemberName("ocean")]
    Ocean,
}
