
using System.Globalization;
using System.Text;
using CsvHelper;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Features.MarketData.DTOs;

namespace EGX.Vision.Infrastructure.MarketData.Importers;

public sealed class CsvPriceImporter : IPriceImporter
{
    public async Task<PriceImportResult> ImportAsync(
        Stream csvStream,
        CancellationToken cancellationToken = default)
    {
        var prices = new List<CsvDailyPriceDto>();
        var issues = new List<PriceImportIssueDto>();

        var seenDates = new HashSet<DateOnly>();

        var options = new CsvReaderOptions
        {
            HasHeader = true,
            Separator = ',',
            SkipEmptyLines = true,
            TrimWhitespace = true,
            TrackLineNumbers = true,
            FormatProvider = CultureInfo.InvariantCulture
        };

        using var csv = CsvReader.Create(
            csvStream,
            options,
            leaveOpen: true);

        await csv.ReadHeaderAsync(cancellationToken);

        var requiredHeaders = new[]
        {
            "Date",
            "Price",
            "Open",
            "High",
            "Low",
            "Vol."
        };

        foreach (var header in requiredHeaders)
        {
            if (!csv.TryGetFieldIndex(
                header,
                out _))
            {
                throw new InvalidDataException(
                    $"Required CSV column is missing: {header}");
            }
        }

        while (await csv.ReadAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var rowNumber = checked((int)csv.RowNumber);
            var rawData = Encoding.UTF8.GetString(csv.RawRecord);

            try
            {
                var date = DateOnly.ParseExact(
                    csv.GetString("Date"),
                    "MM/dd/yyyy",
                    CultureInfo.InvariantCulture);

                var close = ParsePrice(csv.GetString("Price"));
                var open = ParsePrice(csv.GetString("Open"));
                var high = ParsePrice(csv.GetString("High"));
                var low = ParsePrice(csv.GetString("Low"));

                var volume = ParseVolume(csv.GetString("Vol."));


                if (!seenDates.Add(date))
                {
                    throw new FormatException(
                        $"Duplicate date: {date:MM/dd/yyyy}");
                }

                prices.Add(new CsvDailyPriceDto(
                       date,
                       open,
                       high,
                       low,
                       close,
                       volume,
                       rowNumber,
                       rawData));
            }
            catch (Exception ex) when (
                ex is FormatException ||
                ex is OverflowException ||
                ex is ArgumentException ||
                ex is IndexOutOfRangeException ||
                ex is KeyNotFoundException)
            {
                issues.Add(new PriceImportIssueDto(
                    rowNumber,
                    rawData,
                    ex.Message));
            }
        }

        var sortedPrices = prices
            .OrderBy(p => p.Date)
            .ToList();

        return new PriceImportResult(
            sortedPrices,
            issues);
    }

    private static void ValidatePrices(
        decimal open,
        decimal high,
        decimal low,
        decimal close)
    {
        if (open <= 0 || high <= 0 ||
            low <= 0 || close <= 0)
        {
            throw new FormatException(
                "All prices must be greater than zero.");
        }

        if (high < low)
        {
            throw new FormatException(
                "High price cannot be lower than Low price.");
        }

        if (open < low || open > high)
        {
            throw new FormatException(
                "Open price must be between Low and High.");
        }

        if (close < low || close > high)
        {
            throw new FormatException(
                "Close price must be between Low and High.");
        }
    }

    private static decimal ParsePrice(string value)
    {
        if (!decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var result))
        {
            throw new FormatException(
                $"Invalid price value: {value}");
        }

        return result;
    }

    private static long? ParseVolume(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Trim() == "-")
        {
            return null;
        }

        value = value.Trim().ToUpperInvariant();

        decimal multiplier = 1;

        if (value.EndsWith("M"))
        {
            multiplier = 1_000_000m;
            value = value[..^1];
        }
        else if (value.EndsWith("K"))
        {
            multiplier = 1_000m;
            value = value[..^1];
        }

        if (!decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var volume) || volume < 0)
        {
            throw new FormatException(
                $"Invalid volume value: {value}");
        }

        var finalVolume = volume * multiplier;

        if (finalVolume != decimal.Truncate(finalVolume) ||
            finalVolume > long.MaxValue)
        {
            throw new FormatException(
                $"Volume must be a valid whole number: {value}");
        }

        return decimal.ToInt64(finalVolume);
    }
}
