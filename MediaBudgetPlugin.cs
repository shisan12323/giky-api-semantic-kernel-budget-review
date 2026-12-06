using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Microsoft.SemanticKernel;

namespace GikyPlanning;

public sealed class MediaBudgetPlugin
{
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web);

    [KernelFunction("review_saved_media_budget")]
    [Description("Review normalized USD rates from saved media quotes against an explicit planning budget.")]
    public BudgetReview Review(string quoteJson, string budgetUsd)
    {
        if (string.IsNullOrWhiteSpace(quoteJson) || quoteJson.Length > 16384)
            throw new ArgumentException("Provide a planning quote no larger than 16 KiB.");
        var quote = JsonSerializer.Deserialize<Quote>(quoteJson, InputOptions)
            ?? throw new ArgumentException("Enter a saved planning quote.");
        if (quote.Currency != "USD" || quote.Items is null || quote.Items.Length is < 1 or > 50)
            throw new ArgumentException("Expected a USD quote with one to fifty lines.");

        decimal budget = ParseAmount(budgetUsd);
        decimal bases = 0M;
        decimal inputFees = 0M;
        foreach (Line line in quote.Items)
        {
            if (line is null || line.Outputs is < 1 or > 100 || line.ReferenceImages is < 0 or > 100)
                throw new ArgumentException("Invalid planned output or reference count.");
            int billedUnits = line.Unit switch
            {
                "image" when line.DurationSeconds == 0 => line.Outputs,
                "second" when line.DurationSeconds is > 0 and <= 600 => line.Outputs * line.DurationSeconds,
                _ => throw new ArgumentException("Use image with zero duration or second with a known duration."),
            };
            bases += ParseAmount(line.AmountUsd) * billedUnits;
            if (line.Fee is { } fee)
            {
                if (fee.Free is < 0 or > 100)
                    throw new ArgumentException("Invalid number of included input images.");
                inputFees += ParseAmount(fee.AmountUsd) * Math.Max(0, line.ReferenceImages - fee.Free);
            }
        }
        decimal total = bases + inputFees;
        return new BudgetReview(total <= budget ? "within_saved_budget" : "exceeds_saved_budget",
            bases, inputFees, total, budget, quote.Items.Length);
    }

    private static decimal ParseAmount(string? text)
    {
        if (text is null || text.Length > 20 ||
            !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount) ||
            amount < 0M)
            throw new ArgumentException("Use a non-negative USD decimal string.");
        return amount;
    }

    private sealed record Quote(string Currency, Line[]? Items);
    private sealed record Line(string? AmountUsd, string Unit, int DurationSeconds, int Outputs,
        int ReferenceImages, ImageFee? Fee);
    private sealed record ImageFee(string? AmountUsd, int Free);
}

public sealed record BudgetReview(string Outcome, decimal BaseUsd, decimal InputFeesUsd, decimal TotalUsd,
    decimal BudgetUsd, int LineCount);
