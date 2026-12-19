namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }

    /// <summary>Girişsiz başlatılan sohbetin tarayıcı kimliği; giriş yapılınca kullanıcıya bağlanıp temizlenir.</summary>
    public Guid? AnonId { get; set; }

    public int? ChapterId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
