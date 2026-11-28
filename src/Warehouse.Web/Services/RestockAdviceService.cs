using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Warehouse.Web.Data;

namespace Warehouse.Web.Services;

// Settings for the Gemini API. The key itself comes from user-secrets, never from Git.
public class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-3.5-flash-lite";
    public string Endpoint { get; set; } =
        "https://generativelanguage.googleapis.com/v1beta/interactions";
    public string ApiRevision { get; set; } = "2026-05-20";
}

// What the Reports page shows: the advice text and where it came from.
public record RestockAdviceResult(string Text, bool FromGemini, string? Note);

// One line of the stock snapshot we send to the AI. No customer data in here.
public record StockLine(string Sku, string Name, int OnHand, int Reserved, int Available, int SoldLast30Days);

public class RestockAdviceService
{
    private const int LowStockLimit = 5;      // same threshold the Reports page uses
    private const int MaxProductsInPrompt = 40;

    private readonly WarehouseDbContext _db;
    private readonly HttpClient _http;
    private readonly GeminiOptions _options;
    private readonly ILogger<RestockAdviceService> _logger;

    public RestockAdviceService(
        WarehouseDbContext db,
        HttpClient http,
        IOptions<GeminiOptions> options,
        ILogger<RestockAdviceService> logger)
    {
        _db = db;
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<RestockAdviceResult> GetAdviceAsync(CancellationToken ct)
    {
        var lines = await LoadStockSnapshotAsync(ct);

        if (lines.Count == 0)
        {
            return new RestockAdviceResult("There is no stock data yet.", false, null);
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogWarning("Restock advice: Gemini API key is not configured, using rule-based advice.");
            return new RestockAdviceResult(
                BuildRuleBasedAdvice(lines), false, "Gemini key is not configured.");
        }

        try
        {
            var text = await AskGeminiAsync(lines, ct);

            if (!string.IsNullOrWhiteSpace(text))
            {
                return new RestockAdviceResult(text.Trim(), true, null);
            }

            return new RestockAdviceResult(
                BuildRuleBasedAdvice(lines), false, "Gemini returned no text.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Restock advice: Gemini call failed, using rule-based advice.");
            return new RestockAdviceResult(
                BuildRuleBasedAdvice(lines), false, "Gemini could not be reached.");
        }
    }

    // Reads stock and the last 30 days of sales. Only products, never customers.
    private async Task<List<StockLine>> LoadStockSnapshotAsync(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-30);

        var sold = await _db.OrderItems
            .Where(i => i.WarehouseOrder.CreatedAtUtc >= since
                        && i.WarehouseOrder.Status != "Cancelled"
                        && i.WarehouseOrder.Status != "Rejected")
            .GroupBy(i => i.Sku)
            .Select(g => new { Sku = g.Key, Units = g.Sum(i => i.Quantity) })
            .ToDictionaryAsync(x => x.Sku, x => x.Units, ct);

        var stock = await _db.Inventories
            .AsNoTracking()
            .Select(i => new
            {
                i.WarehouseProduct.Sku,
                i.WarehouseProduct.Name,
                i.OnHandQuantity,
                i.ReservedQuantity
            })
            .ToListAsync(ct);

        return stock
            .Select(s => new StockLine(
                s.Sku,
                s.Name,
                s.OnHandQuantity,
                s.ReservedQuantity,
                s.OnHandQuantity - s.ReservedQuantity,
                sold.GetValueOrDefault(s.Sku)))
            // The products most likely to need action come first.
            .OrderBy(l => l.Available)
            .ThenByDescending(l => l.SoldLast30Days)
            .Take(MaxProductsInPrompt)
            .ToList();
    }

    private async Task<string?> AskGeminiAsync(List<StockLine> lines, CancellationToken ct)
    {
        var prompt = new StringBuilder();
        prompt.AppendLine("SKU | Name | OnHand | Reserved | Available | SoldLast30Days");
        foreach (var l in lines)
        {
            prompt.AppendLine($"{l.Sku} | {l.Name} | {l.OnHand} | {l.Reserved} | {l.Available} | {l.SoldLast30Days}");
        }

        var body = new
        {
            model = _options.Model,
            system_instruction =
                "You are an inventory planner for a small online store's warehouse. " +
                "Use only the table you are given and do not invent data. " +
                "A product is low on stock when 5 or fewer units are available, even if it sold nothing recently. " +
                "For every low-stock product suggest a reorder quantity of at least 1, sized so that the stock " +
                "after the reorder is about twice its last-30-day sales, and never below 10 units in total. " +
                "Products that are well stocked and selling slowly need no reorder, so leave them out. " +
                "Reply with at most 5 short bullet points, most urgent first. " +
                "Each bullet has the SKU, the product name, the suggested reorder quantity and a short reason.",
            input = prompt.ToString(),
            generation_config = new { max_output_tokens = 1000 }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", _options.ApiKey);
        request.Headers.Add("Api-Revision", _options.ApiRevision);

        var watch = Stopwatch.StartNew();
        using var response = await _http.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        watch.Stop();

        if (!response.IsSuccessStatusCode)
        {
            // The error body can help us debug, but it is trimmed and never contains our key.
            _logger.LogWarning(
                "Restock advice: Gemini answered {Status} in {Ms} ms: {Body}",
                (int)response.StatusCode, watch.ElapsedMilliseconds, Trim(json));
            throw new HttpRequestException($"Gemini returned {(int)response.StatusCode}.");
        }

        _logger.LogInformation(
            "Restock advice: Gemini answered {Status} in {Ms} ms for {Count} products.",
            (int)response.StatusCode, watch.ElapsedMilliseconds, lines.Count);

        var text = ExtractText(json);

        if (text is null)
        {
            // Unknown reply shape: log it so we can fix the parser from real output.
            _logger.LogWarning("Restock advice: could not find text in Gemini reply: {Body}", Trim(json));
        }

        return text;
    }

    // The reply shape is not guaranteed, so we look in the two places text can appear.
    private static string? ExtractText(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Interactions API: steps[] -> content[] -> text
        if (root.TryGetProperty("steps", out var steps) && steps.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<string>();

            foreach (var step in steps.EnumerateArray())
            {
                if (step.TryGetProperty("type", out var type) && type.GetString() != "model_output")
                {
                    continue;
                }

                if (step.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
                {
                    foreach (var block in content.EnumerateArray())
                    {
                        if (block.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        {
                            parts.Add(t.GetString()!);
                        }
                    }
                }
            }

            if (parts.Count > 0)
            {
                return string.Join("\n", parts);
            }
        }

        // Older generateContent shape: candidates[0].content.parts[].text
        if (root.TryGetProperty("candidates", out var candidates)
            && candidates.ValueKind == JsonValueKind.Array
            && candidates.GetArrayLength() > 0
            && candidates[0].TryGetProperty("content", out var c)
            && c.TryGetProperty("parts", out var partList)
            && partList.ValueKind == JsonValueKind.Array)
        {
            var parts = partList.EnumerateArray()
                .Where(p => p.TryGetProperty("text", out _))
                .Select(p => p.GetProperty("text").GetString()!)
                .ToList();

            if (parts.Count > 0)
            {
                return string.Join("\n", parts);
            }
        }

        return null;
    }

    // Fallback: simple rules, so the page still helps when the AI is not available.
    private static string BuildRuleBasedAdvice(List<StockLine> lines)
    {
        var needs = lines.Where(l => l.Available <= LowStockLimit).ToList();

        if (needs.Count == 0)
        {
            return "No product is low on stock right now.";
        }

        var text = new StringBuilder();
        foreach (var l in needs)
        {
            // Aim for twice the last month's sales, and never less than 10 units in total.
            var target = Math.Max(10, l.SoldLast30Days * 2);
            var reorder = Math.Max(target - l.Available, 1);
            text.AppendLine(
                $"- {l.Sku} ({l.Name}): {l.Available} available, {l.SoldLast30Days} sold in 30 days. Reorder about {reorder}.");
        }

        return text.ToString().TrimEnd();
    }

    private static string Trim(string value) =>
        value.Length <= 500 ? value : value[..500] + "...";
}
