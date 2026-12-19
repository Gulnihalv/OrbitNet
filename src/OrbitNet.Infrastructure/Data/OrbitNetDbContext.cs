using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Data;

public sealed class OrbitNetDbContext(DbContextOptions<OrbitNetDbContext> options) : DbContext(options)
{
    public const int EmbeddingDimensions = 1024;

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Chunk> Chunks => Set<Chunk>();
    public DbSet<IndexVersion> IndexVersions => Set<IndexVersion>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageCitation> MessageCitations => Set<MessageCitation>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<ChapterTask> ChapterTasks => Set<ChapterTask>();
    public DbSet<UserChapterProgress> UserChapterProgress => Set<UserChapterProgress>();
    public DbSet<UserTaskProgress> UserTaskProgress => Set<UserTaskProgress>();
    public DbSet<XpEvent> XpEvents => Set<XpEvent>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();
    public DbSet<Feedback> Feedback => Set<Feedback>();
    public DbSet<EvalRun> EvalRuns => Set<EvalRun>();
    public DbSet<RateLimitEvent> RateLimitEvents => Set<RateLimitEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        ConfigureIndex(modelBuilder);
        ConfigureChat(modelBuilder);
        ConfigureLearning(modelBuilder);
        ConfigureOperations(modelBuilder);
    }

    private static void ConfigureIndex(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(e =>
        {
            e.ToTable("documents");
            e.HasIndex(x => new { x.Repo, x.Path }).IsUnique();
            CreatedNow(e.Property(x => x.IndexedAt));
        });

        modelBuilder.Entity<IndexVersion>(e =>
        {
            e.ToTable("index_versions");
            e.Property(x => x.Strategy).HasColumnType("jsonb");
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<Chunk>(e =>
        {
            e.ToTable("chunks", t =>
            {
                t.HasCheckConstraint("ck_chunks_content_type", "content_type IN ('text', 'code', 'mixed')");
                t.HasCheckConstraint("ck_chunks_language", "language IN ('en', 'tr')");
            });
            e.HasKey(x => new { x.IndexVersion, x.ChunkId });
            e.Property(x => x.ChunkId).HasMaxLength(32).HasColumnType("text");
            e.Property(x => x.Language).HasDefaultValue("en");
            e.Property(x => x.Embedding).HasColumnType($"vector({EmbeddingDimensions})");

            e.HasOne<IndexVersion>().WithMany().HasForeignKey(x => x.IndexVersion).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Document>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.Embedding).HasMethod("hnsw").HasOperators("vector_cosine_ops");
            e.HasIndex(x => x.SearchVector).HasMethod("gin");
            e.HasIndex(x => new { x.IndexVersion, x.Version, x.Product });
            e.HasIndex(x => new { x.IndexVersion, x.ContentHash });
        });
    }

    private static void ConfigureChat(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasIndex(x => x.GithubId).IsUnique();
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<Conversation>(e =>
        {
            e.ToTable("conversations");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            e.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId);
            e.HasIndex(x => x.AnonId);
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.ToTable("messages");
            // Günlük bütçe toplamı created_at aralığıyla okunur.
            e.HasIndex(x => x.CreatedAt);
            // Sentinel true: false değeri açıkça yazılsın, veritabanı varsayılanına düşmesin.
            e.Property(x => x.IsComplete).HasDefaultValue(true).HasSentinel(true);
            e.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId);
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<MessageCitation>(e =>
        {
            e.ToTable("message_citations");
            e.HasKey(x => new { x.MessageId, x.IndexVersion, x.ChunkId });
            e.HasOne<Message>().WithMany().HasForeignKey(x => x.MessageId);
            e.HasOne<Chunk>().WithMany().HasForeignKey(x => new { x.IndexVersion, x.ChunkId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Feedback>(e =>
        {
            e.ToTable("feedback");
            e.HasOne<Message>().WithMany().HasForeignKey(x => x.MessageId);
            CreatedNow(e.Property(x => x.CreatedAt));
        });
    }

    private static void ConfigureLearning(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Chapter>(e =>
        {
            e.ToTable("chapters");
            e.Property(x => x.Planet).HasColumnType("jsonb");
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<ChapterTask>(e =>
        {
            e.ToTable("chapter_tasks");
            e.HasKey(x => new { x.ChapterId, x.Key });
            e.Property(x => x.StarterQuestions).HasColumnType("jsonb");
            e.Property(x => x.Exercise).HasColumnType("jsonb");
            e.HasOne<Chapter>().WithMany(x => x.Tasks).HasForeignKey(x => x.ChapterId);
            e.HasIndex(x => x.ChapterId);
        });

        modelBuilder.Entity<UserTaskProgress>(e =>
        {
            e.ToTable("user_task_progress");
            e.HasKey(x => new { x.UserId, x.ChapterId, x.TaskKey });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            // İlerlemesi olan bir görev veritabanından da silinemez.
            e.HasOne<ChapterTask>().WithMany().HasForeignKey(x => new { x.ChapterId, x.TaskKey })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserChapterProgress>(e =>
        {
            e.ToTable("user_chapter_progress");
            e.HasKey(x => new { x.UserId, x.ChapterId });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            e.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId);
        });

        modelBuilder.Entity<XpEvent>(e =>
        {
            e.ToTable("xp_events");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<Quiz>(e =>
        {
            e.ToTable("quizzes");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            e.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId);
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<QuizQuestion>(e =>
        {
            e.ToTable("quiz_questions");
            e.Property(x => x.Options).HasColumnType("jsonb");
            e.HasOne<Quiz>().WithMany().HasForeignKey(x => x.QuizId);
            e.HasOne<Chunk>().WithMany().HasForeignKey(x => new { x.IndexVersion, x.ChunkId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuizAttempt>(e =>
        {
            e.ToTable("quiz_attempts");
            e.HasOne<Quiz>().WithMany().HasForeignKey(x => x.QuizId);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<QuizAnswer>(e =>
        {
            e.ToTable("quiz_answers");
            e.HasKey(x => new { x.AttemptId, x.QuestionId });
            e.HasOne<QuizAttempt>().WithMany().HasForeignKey(x => x.AttemptId);
            e.HasOne<QuizQuestion>().WithMany().HasForeignKey(x => x.QuestionId);
            CreatedNow(e.Property(x => x.AnsweredAt));
        });
    }

    private static void ConfigureOperations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EvalRun>(e =>
        {
            e.ToTable("eval_runs", t => t.HasCheckConstraint("ck_eval_runs_split", "split IN ('dev', 'test')"));
            e.Property(x => x.Config).HasColumnType("jsonb");
            // Sondaki rakam snake_case'te ayrılmadığı için adlar açıkça veriliyor.
            e.Property(x => x.RecallAt5).HasColumnName("recall_at_5");
            e.Property(x => x.NdcgAt10).HasColumnName("ndcg_at_10");
            e.HasOne<IndexVersion>().WithMany().HasForeignKey(x => x.IndexVersion);
            CreatedNow(e.Property(x => x.CreatedAt));
        });

        modelBuilder.Entity<RateLimitEvent>(e =>
        {
            e.ToTable("rate_limit_events");
            e.HasIndex(x => new { x.UserId, x.Kind, x.CreatedAt });
            e.HasIndex(x => new { x.AnonId, x.Kind, x.CreatedAt });
            e.HasIndex(x => new { x.IpHash, x.Kind, x.CreatedAt });
            CreatedNow(e.Property(x => x.CreatedAt));
        });
    }

    private static void CreatedNow(PropertyBuilder<DateTimeOffset> property) => property.HasDefaultValueSql("now()");
}
