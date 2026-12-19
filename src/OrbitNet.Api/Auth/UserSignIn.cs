using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Auth;

internal static class UserSignIn
{
    /// <summary>
    /// GitHub hesabının kullanıcı satırını oluşturur ya da günceller ve aynı tarayıcıda girişsiz
    /// başlanan sohbetleri bu kullanıcıya bağlar.
    /// </summary>
    public static async Task<Guid> CompleteAsync(
        OrbitNetDbContext db, long githubId, string login, string? avatarUrl, Guid? anonId, CancellationToken ct)
    {
        var user = await UpsertAsync(db, githubId, login, avatarUrl, ct);

        if (anonId is { } anon)
        {
            await db.Conversations
                .Where(c => c.UserId == null && c.AnonId == anon)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(c => c.UserId, user.Id).SetProperty(c => c.AnonId, (Guid?)null), ct);
        }

        return user.Id;
    }

    private static async Task<User> UpsertAsync(
        OrbitNetDbContext db, long githubId, string login, string? avatarUrl, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.GithubId == githubId, ct);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                GithubId = githubId,
                GithubLogin = login,
                AvatarUrl = avatarUrl,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
                return user;
            }
            catch (DbUpdateException)
            {
                // Aynı hesabın iki ilk girişi yarıştı; kazananın satırı okunur.
                db.Entry(user).State = EntityState.Detached;
                user = await db.Users.SingleAsync(u => u.GithubId == githubId, ct);
            }
        }

        user.GithubLogin = login;
        user.AvatarUrl = avatarUrl;
        await db.SaveChangesAsync(ct);
        return user;
    }
}
