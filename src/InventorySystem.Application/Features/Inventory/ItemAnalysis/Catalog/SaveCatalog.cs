using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Domain.Inventory.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;

public record CatalogRow(
    string Code, string Name, string? Parent = null, string? Alias = null,
    string? Category = null, string? Unit = null, string? PreviousName = null);

public record SaveCatalog(string Kind, List<CatalogRow> Rows) : IRequest<bool>;

public sealed class SaveCatalogHandler(ICatalogContext db, ICurrentUserService user)
    : IRequestHandler<SaveCatalog, bool>
{
    private static bool Valid(CatalogRow row) =>
        !string.IsNullOrWhiteSpace(row.Code) && row.Code.Length <= 50 &&
        row.Code.All(char.IsAsciiDigit) && !string.IsNullOrWhiteSpace(row.Name) &&
        row.Name.Length <= 200 && row.Alias?.Length is not > 300 &&
        row.Category?.Length is not > 200 && row.Unit?.Length is not > 100;

    public async Task<bool> Handle(SaveCatalog request, CancellationToken ct)
    {
        if (!user.IsManager || request.Kind is not ("main" or "sub" or "item") ||
            request.Rows is not { Count: > 0 and <= 5000 } ||
            request.Rows.Any(r => r is null || !Valid(r)) ||
            request.Rows.Select(r => r.Code).Distinct().Count() != request.Rows.Count)
            return false;

        var main = await db.Main.ToDictionaryAsync(r => r.Code, ct);
        var sub = await db.Sub.ToDictionaryAsync(r => r.Code, ct);
        var rules = await db.Rules.ToDictionaryAsync(r => r.Prefix, ct);
        var entries = await db.Entries.ToDictionaryAsync(i => i.Code, ct);
        var index = new CatalogIndex(new Guide([..main.Values], [..sub.Values], [..entries.Values]), rules.Values);

        foreach (var row in request.Rows)
        {
            var code = row.Code;
            var name = row.Name.Trim();
            if (request.Kind == "item")
            {
                var target = index.Resolve(code)?.SubCode;
                if (target is null) return false;
                if (!entries.TryGetValue(code, out var entry))
                {
                    if (row.PreviousName is not null) return false;
                    entry = new GuideItem { Code = code, Name = name, SubCode = target };
                    db.Entries.Add(entry);
                }
                else if (entry.Name != row.PreviousName || entry.SubCode != target) return false;

                entry.Name = name;
                entry.Alias = row.Alias?.Trim();
                entry.Category = row.Category?.Trim();
                entry.Unit = row.Unit?.Trim();
                continue;
            }

            if (request.Kind == "main" && main.TryGetValue(code, out var parent))
            {
                if (row.PreviousName != parent.Name) return false;
                parent.Name = name;
                continue;
            }
            if (request.Kind == "sub" && sub.TryGetValue(code, out var child))
            {
                if (row.PreviousName != child.Name || row.Parent != child.MainCode) return false;
                child.Name = name;
                continue;
            }

            // Never silently move existing guide entries or override reserved ranges.
            if (rules.ContainsKey(code) || row.PreviousName is not null ||
                entries.Keys.Any(k => k.StartsWith(code, StringComparison.Ordinal))) return false;
            if (request.Kind == "main")
            {
                if (index.Resolve(code) != null) return false;
                db.Main.Add(new MainCategory { Code = code, Name = name });
                db.Rules.Add(new PrefixRule { Prefix = code, MainCode = code });
            }
            else
            {
                if (row.Parent is null || index.Resolve(code)?.MainCode != row.Parent) return false;
                db.Sub.Add(new SubCategory { Code = code, Name = name, MainCode = row.Parent });
                db.Rules.Add(new PrefixRule { Prefix = code, MainCode = row.Parent, SubCode = code });
            }
        }

        // EF commits the entire batch atomically. Import never overwrites existing codes.
        await db.SaveChangesAsync(ct);
        return true;
    }
}
