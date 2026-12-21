using System.Security.Cryptography;
using System.Text.Json;
using InventorySystem.Domain.Inventory.Catalog;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;

public record Guide(List<MainCategory> Main, List<SubCategory> Sub, List<GuideItem> Entries);

public sealed class CatalogIndex
{
    public Guide Data { get; }
    private readonly Dictionary<string, PrefixRule> rules;
    private readonly Dictionary<string, GuideItem> entries;
    private readonly Dictionary<string, string> names;
    private readonly int maxLength;

    public static async Task<CatalogIndex> Load(ICatalogContext db, CancellationToken ct)
    {
        var guide = new Guide(
            await db.Main.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct),
            await db.Sub.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct),
            await db.Entries.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct));

        return new CatalogIndex(guide, await db.Rules.AsNoTracking().ToListAsync(ct));
    }

    public CatalogIndex(Guide guide, IEnumerable<PrefixRule> prefixes)
    {
        Data = guide;
        rules = prefixes.ToDictionary(r => r.Prefix);
        entries = guide.Entries.ToDictionary(i => i.Code);
        names = guide.Main.ToDictionary(i => i.Code, i => i.Name);
        foreach (var sub in guide.Sub) names.Add(sub.Code, sub.Name);
        maxLength = rules.Keys.Max(key => key.Length);
    }

    public static string Normalize(string code) => string.Concat(code.Trim().Select(c => c switch
    {
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        _ => c
    }));

    public PrefixRule? Resolve(string number)
    {
        var key = Normalize(number);
        for (var n = Math.Min(key.Length, maxLength); n > 0; n--)
            if (rules.TryGetValue(key[..n], out var rule)) return rule;
        return null;
    }

    public ClassifiedLine Classify(
        CountLine row, IDictionary<int, List<ReviewDecision>> reviews, InventoryLink? link)
    {
        var number = Normalize(row.Code);
        var expected = Resolve(number);
        var status = link?.LocationStatus ?? "Unlinked";
        var prefix = link?.RulePrefix;
        var rule = prefix is null ? null : rules.GetValueOrDefault(prefix);
        var entry = link?.CatalogCode is string code ? entries.GetValueOrDefault(code) : null;
        var reference = entries.GetValueOrDefault(number);
        if (expected?.Prefix != prefix || reference?.Code != link?.CatalogCode)
        {
            // Imports outside the application must not silently misclassify a balance.
            if (status == "Linked") status = "Stale";
            rule = expected;
            entry = reference;
        }
        var main = rule?.MainCode ?? "?";
        var sub = rule?.SubCode ?? "";
        // A decision expires when the item, its classification or the guide reference changes.
        var proof = JsonSerializer.SerializeToUtf8Bytes(new
        {
            row.DetailId, row.Session, row.Code, row.Name, row.Alias, row.Category, rule,
            parent = names.GetValueOrDefault(main), child = names.GetValueOrDefault(sub), entry
        });
        var signature = Convert.ToHexString(SHA256.HashData(proof));
        reviews.TryGetValue(row.DetailId, out var previous);
        var decision = previous?.FirstOrDefault(r => r.Signature == signature);
        return new(row, main, sub, rule?.Note, signature, decision?.Note,
            link?.ItemLocationId, status);
    }
}
