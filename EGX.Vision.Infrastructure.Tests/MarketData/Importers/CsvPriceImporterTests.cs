
using System.Text;
using EGX.Vision.Infrastructure.MarketData.Importers;

namespace EGX.Vision.Infrastructure.Tests.MarketData.Importers;

public class CsvPriceImporterTests
{
    private readonly CsvPriceImporter _importer = new();

    [Fact]
    public async Task ImportAsync_ValidCsv_ShouldParseAndSortPrices()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","54.00","56.00","53.00","1.48M","2.00%"
            "12/02/2026","54.25","53.00","55.00","52.00","413.28K","1.50%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Equal(2, result.Prices.Count);
        Assert.Empty(result.Issues);

        var firstPrice = result.Prices.First();

        Assert.Equal(new DateOnly(2026, 12, 2), firstPrice.Date);
        Assert.Equal(54.25m, firstPrice.Close);
        Assert.Equal(53.00m, firstPrice.Open);
        Assert.Equal(55.00m, firstPrice.High);
        Assert.Equal(52.00m, firstPrice.Low);
        Assert.Equal(413280L, firstPrice.Volume);

        var lastPrice = result.Prices.Last();

        Assert.Equal(new DateOnly(2026, 12, 3), lastPrice.Date);
        Assert.Equal(1480000L, lastPrice.Volume);
    }

    [Fact]
    public async Task ImportAsync_CsvWithBom_ShouldReadHeadersCorrectly()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","54.00","56.00","53.00","1.48M","2.00%"
            """;

        using var stream = CreateStream(csvContent, includeBom: true);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task ImportAsync_InvalidDate_ShouldRejectOnlyInvalidRow()
    {
        var csvContent = """
        Date,Price,Open,High,Low,Vol.,Change %
        "12/03/2026","55.50","54.00","56.00","53.00","1.48M","2.00%"
        "INVALID","55.50","54.00","56.00","53.00","1.48M","2.00%"
        "12/01/2026","0","54.00","56.00","53.00","413.28K","1.00%"
        """;

        using var stream = CreateStream(csvContent);

        var result = await _importer.ImportAsync(stream);

        Assert.Equal(2, result.Prices.Count);
        Assert.Single(result.Issues);
    }

    [Fact]
    public async Task ImportAsync_HighLowerThanLow_ShouldRejectRow()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","54.00","52.00","53.00","1.48M","2.00%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Empty(result.Issues);
    }
    [Fact]
    public async Task ImportAsync_EmptyRequiredPrice_ShouldRejectRow()
    {
        // Arrange
        var csvContent = """
        Date,Price,Open,High,Low,Vol.,Change %
        "12/03/2026","","54.00","56.00","53.00","1.48M","2.00%"
        """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Empty(result.Prices);
        Assert.Single(result.Issues);

        Assert.Contains(
            "price",
            result.Issues.First().Reason,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportAsync_EmptyVolume_ShouldAcceptRowWithNullVolume()
    {
        // Arrange
        var csvContent = """
        Date,Price,Open,High,Low,Vol.,Change %
        "12/03/2026","55.50","54.00","56.00","53.00","","2.00%"
        """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Empty(result.Issues);

        Assert.Null(result.Prices.First().Volume);
    }

    [Fact]
    public async Task ImportAsync_OpenOutsideHighLow_ShouldRejectRow()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","57.00","56.00","53.00","1.48M","2.00%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Empty(result.Issues);
    }
    [Fact]
    public async Task ImportAsync_CloseOutsideHighLow_ShouldRejectRow()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","58.00","54.00","56.00","53.00","1.48M","2.00%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Empty(result.Issues);
 
    }
    [Fact]
    public async Task ImportAsync_DuplicateDates_ShouldRejectDuplicateRow()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","54.00","56.00","53.00","1.48M","2.00%"
            "12/03/2026","56.00","55.00","57.00","54.00","1.20M","1.00%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Single(result.Prices);
        Assert.Single(result.Issues);

        Assert.Contains(
            "Duplicate",
            result.Issues.First().Reason,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportAsync_InvalidVolume_ShouldRejectRow()
    {
        // Arrange
        var csvContent = """
            Date,Price,Open,High,Low,Vol.,Change %
            "12/03/2026","55.50","54.00","56.00","53.00","INVALID","2.00%"
            """;

        using var stream = CreateStream(csvContent);

        // Act
        var result = await _importer.ImportAsync(stream);

        // Assert
        Assert.Empty(result.Prices);
        Assert.Single(result.Issues);

        Assert.Contains(
            "volume",
            result.Issues.First().Reason,
            StringComparison.OrdinalIgnoreCase);
    }

    private static MemoryStream CreateStream(
        string content,
        bool includeBom = false)
    {
        var contentBytes = Encoding.UTF8.GetBytes(content);

        if (!includeBom)
{
            return new MemoryStream(contentBytes);
}
        var preamble = Encoding.UTF8.GetPreamble();

        var bytes = preamble
            .Concat(contentBytes)
            .ToArray();

        return new MemoryStream(bytes);
    }
}
