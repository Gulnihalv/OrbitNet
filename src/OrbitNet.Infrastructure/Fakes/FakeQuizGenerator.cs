using OrbitNet.Core.Quiz;

namespace OrbitNet.Infrastructure.Fakes;

public sealed class FakeQuizGenerator : IQuizGenerator
{
    public Task<IReadOnlyList<QuizQuestionDraft>> GenerateAsync(QuizRequest request, CancellationToken ct)
    {
        var ids = FakeChunkStore.Chunks.Select(c => c.ChunkId).ToArray();

        QuizQuestionDraft[] all =
        [
            new("DbContext örnekleri ASP.NET Core'da varsayılan olarak hangi yaşam süresiyle kaydedilir?",
                ["Singleton", "Scoped", "Transient", "Static"], 1,
                "AddDbContext, DbContext'i varsayılan olarak scoped kaydeder.",
                "ASP.NET Core uygulamalarında AddDbContext ile kaydedilir ve varsayılan olarak scoped yaşam süresine sahiptir.",
                ids[0]),
            new("Aynı DbContext örneği birden çok iş parçacığında aynı anda kullanılabilir mi?",
                ["Evet, iş parçacığı güvenlidir", "Hayır, iş parçacığı güvenli değildir", "Yalnızca okuma için evet", "Yalnızca Linux'ta evet"], 1,
                "DbContext örnekleri iş parçacığı güvenli değildir.",
                "DbContext örnekleri iş parçacığı güvenli değildir; aynı örnek aynı anda birden çok iş parçacığında kullanılmamalıdır.",
                ids[0]),
            new("Yalnızca okuma amaçlı sorgularda izleme maliyetini kaldırmak için hangi yöntem kullanılır?",
                ["AsNoTracking", "AsSplitQuery", "Include", "SaveChanges"], 0,
                "AsNoTracking, değişiklik izlemeyi kapatır.",
                "Yalnızca okuma amaçlı sorgularda AsNoTracking kullanmak izleme maliyetini ortadan kaldırır.",
                ids[1]),
            new("Bekleyen geçişleri veritabanına uygulayan komut hangisidir?",
                ["dotnet ef migrations add", "dotnet ef database update", "dotnet ef dbcontext scaffold", "dotnet ef migrations remove"], 1,
                "database update bekleyen geçişleri uygular; migrations add yeni geçiş oluşturur.",
                "dotnet ef database update komutu ise bekleyen geçişleri veritabanına uygular.",
                ids[2]),
            new("Birden çok düzeyde ilişkili veriyi yüklemek için Include'dan sonra hangi yöntem kullanılır?",
                ["ThenInclude", "AlsoInclude", "NextInclude", "IncludeAll"], 0,
                "Çok düzeyli eager loading için ThenInclude kullanılır.",
                "Birden çok düzeyde ilişkili veriyi yüklemek için ThenInclude kullanılır.",
                ids[3]),
        ];

        return Task.FromResult<IReadOnlyList<QuizQuestionDraft>>(all.Take(request.QuestionCount).ToList());
    }
}
