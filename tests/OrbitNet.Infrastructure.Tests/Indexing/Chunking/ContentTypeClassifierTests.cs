using OrbitNet.Infrastructure.Indexing.Chunking;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class ContentTypeClassifierTests
{
    [Fact]
    public void Classify_ProseOnly_ReturnsText()
    {
        const string content = """
            ## Column data types

            Entity Framework Core maps .NET types to database column types automatically.
            You can override the default mapping using Fluent API or Data Annotations.
            """;

        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Text, result);
    }

    [Fact]
    public void Classify_CodeBlockOnly_ReturnsCode()
    {
        const string content = """
            ```csharp
            modelBuilder.Entity<Blog>()
                .Property(b => b.Url)
                .HasColumnType("varchar(200)");
            ```
            """;

        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Code, result);
    }

    [Fact]
    public void Classify_ShortLabelWithCodeBlock_ReturnsCode()
    {
        const string content = """
            Fluent API:

            ```csharp
            modelBuilder.Entity<Blog>().ToTable("Blogs");
            ```
            """;

        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Code, result);
    }

    [Fact]
    public void Classify_SubstantialProseAndCode_ReturnsMixed()
    {
        const string content = """
            Use the HasColumnType method to specify the exact database type for a column.
            This is useful when you need a non-default precision or character set.

            ```csharp
            modelBuilder.Entity<Blog>()
                .Property(b => b.Url)
                .HasColumnType("varchar(200)");
            ```
            """;

        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Mixed, result);
    }

    [Fact]
    public void Classify_EmptyCodeBlockWithProse_ReturnsText()
    {
        const string content = """
            Some explanation text.

            ```csharp
            ```
            """;

        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Text, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n\t  ")]
    public void Classify_EmptyOrWhitespace_ReturnsText(string content)
    {
        var result = ContentTypeClassifier.Classify(content);

        Assert.Equal(ContentTypeClassifier.Text, result);
    }
}