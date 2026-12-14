using InventorySystem.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;

public class GetPotentialMatchesQueryHandler : IRequestHandler<GetPotentialMatchesQuery, GetPotentialMatchesResponse>{
    private readonly IApplicationDbContext _context;
    private const int MaxSuggestionsPerSurplus = 10;
    private static readonly HashSet<string> IgnoredWords = new(StringComparer.Ordinal){"من","مع","على","في","الى","الي","و","the","and","for","with","size","قياس","مقاس","رقم","لون"};
    private static readonly string[][] ItemTypes = {
        new[]{"بنطرون","بنطلون","بنطلونات","بنطرونات","pants","trousers","jeans"},
        new[]{"قميص","قمصان","shirt","shirts"},
        new[]{"تيشيرت","تيشرت","تي شيرت","tshirt","t-shirt"},
        new[]{"جاكيت","ستره","سترة","jacket","coat","blazer"},
        new[]{"حذاء","احذيه","احذية","shoe","shoes"},
        new[]{"فستان","فساتين","dress","dresses"},
        new[]{"تنوره","تنورة","skirt"},
        new[]{"شورت","shorts"},
        new[]{"جوارب","جواريب","جورب","شراب","socks"},
        new[]{"حزام","احزمه","احزمة","belt"},
        new[]{"حقيبه","حقيبة","جنطه","جنطة","bag"},
        new[]{"بلوزه","بلوزة","blouse"},
        new[]{"تراك","tracksuit"},
        new[]{"اوفر","اوفرول","overall","overalls"},
        new[]{"قاط","قوط","suit"},
        new[]{"طقم","set"},
        new[]{"بدي","body"},
        new[]{"ستريج","stretch"},
        new[]{"بجامه","بيجامه","pajamas"},
        new[]{"صندل","صنادل","sandal"},
        new[]{"شال","shawl"}
    };

    public GetPotentialMatchesQueryHandler(IApplicationDbContext context){ _context = context; }

    private sealed class Candidate{
        public int DetailId { get; init; }
        public int ItemId { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Name2 { get; init; }
        public int UnitId { get; init; }
        public string UnitArabic { get; init; } = string.Empty;
        public string? UnitEnglish { get; init; }
        public decimal Difference { get; init; }
        public string Type { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public HashSet<string> Words { get; set; } = new(StringComparer.Ordinal);
    }

    private sealed class ScoredMatch{
        public Candidate Deficit { get; init; } = null!;
        public decimal Similarity { get; init; }
        public decimal Gap { get; init; }
    }

    private static string Normalize(string? name){
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;
        var result = new StringBuilder(name.Length);
        foreach (var original in name.Trim().ToLowerInvariant()){
            var c = original switch { 'أ' or 'إ' or 'آ' => 'ا', 'ى' => 'ي', 'ة' => 'ه', 'ؤ' => 'و', 'ئ' => 'ي', 'ـ' => ' ', _ => original };
            if (char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            result.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return string.Join(' ',result.ToString().Split(' ',StringSplitOptions.RemoveEmptyEntries));
    }

    private static string DetectType(string normalized){
        var padded = " " + normalized + " ";
        if (padded.Contains(" بجامه ") || padded.Contains(" بيجامه ")) return "pajamas";
        for (var i = 0;i < ItemTypes.Length;i++){
            foreach (var word in ItemTypes[i]){
                if (padded.Contains(" " + Normalize(word) + " ",StringComparison.Ordinal)) return i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        return string.Empty;
    }

    private static string Audience(string normalized){
        var words = normalized.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if (words.Any(x => x is "رجالي" or "رجال" or "men" or "mens")) return "men";
        if (words.Any(x => x is "نسائي" or "نسائيه" or "نساء" or "women" or "womens")) return "women";
        if (words.Any(x => x is "بناتي" or "بنات" or "girls")) return "girls";
        if (words.Any(x => x is "ولادي" or "اولادي" or "اولاد" or "boys")) return "boys";
        if (words.Any(x => x is "اطفال" or "طفل" or "kids" or "children")) return "kids";
        return string.Empty;
    }

    private static string CanonicalWord(string word){
        foreach (var aliases in ItemTypes){
            if (aliases.Any(alias => Normalize(alias) == word)) return Normalize(aliases[0]);
        }
        return word switch { "اطفال" or "طفل" => "اطفال", "ولادي" or "اولادي" => "ولادي", _ => word };
    }

    private static HashSet<string> GetWords(string normalized){
        return normalized.Split(' ',StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length >= 2 && !IgnoredWords.Contains(x) && !x.All(char.IsDigit))
            .Select(CanonicalWord).ToHashSet(StringComparer.Ordinal);
    }

    private static decimal Similarity(Candidate surplus,Candidate deficit){
        if (surplus.Words.Count == 0 || deficit.Words.Count == 0) return 0m;
        if (surplus.Type != deficit.Type) return 0m;
        if (surplus.Audience.Length > 0 && deficit.Audience.Length > 0 && surplus.Audience != deficit.Audience) return 0m;
        var common = surplus.Words.Intersect(deficit.Words,StringComparer.Ordinal).Count();
        if (common < 2) return 0m;
        var score = (decimal)common / Math.Min(surplus.Words.Count,deficit.Words.Count);
        var coverage = (decimal)common / Math.Max(surplus.Words.Count,deficit.Words.Count);
        if (surplus.Type.Length == 0) return coverage >= 0.75m ? coverage : 0m;
        return score >= 0.60m ? (score + coverage) / 2m : 0m;
    }

    public Task<GetPotentialMatchesResponse> Handle(GetPotentialMatchesQuery request,CancellationToken cancellationToken) => BuildAsync(request, false, cancellationToken);

    internal async Task<IReadOnlyList<PotentialMatchPair>> GetAllAsync(int sessionId,CancellationToken ct) =>
        (await BuildAsync(new GetPotentialMatchesQuery(sessionId), true, ct)).Items;

    private async Task<GetPotentialMatchesResponse> BuildAsync(GetPotentialMatchesQuery request,bool all,CancellationToken cancellationToken){
        var page = Math.Max(1,request.PageNumber);
        var size = Math.Clamp(request.PageSize,1,100);
        var candidates = await _context.InventoryDetails.AsNoTracking()
            .Where(x => x.InventorySessionId == request.SessionId && !x.InventorySession!.IsDeleted && !x.Item!.IsDeleted && x.Item.UnitId.HasValue && x.QuantityDifference.HasValue && (x.QuantityDifference.Value >= 10m || x.QuantityDifference.Value <= -10m))
            .Select(x => new Candidate{
                DetailId = x.Id,ItemId = x.ItemId,Code = x.Item!.ItemCode,Name = x.Item.ItemName1,Name2 = x.Item.ItemName2,
                UnitId = x.Item.UnitId!.Value,UnitArabic = x.Item.Unit!.UnitNameArabic,
                UnitEnglish = x.Item.Unit.UnitNameEnglish,Difference = x.QuantityDifference!.Value
            }).ToListAsync(cancellationToken);
        foreach (var candidate in candidates){
            var normalized = Normalize(candidate.Name);
            candidate.Type = DetectType(normalized);
            candidate.Audience = Audience(normalized);
            if (candidate.Audience.Length == 0) candidate.Audience = Audience(Normalize(candidate.Name2));
            candidate.Words = GetWords(normalized + " " + Normalize(candidate.Name2));
        }
        var negatives = candidates.Where(x => x.Difference < 0)
            .GroupBy(x => (x.UnitId,x.Type))
            .ToDictionary(g => g.Key,g => g.OrderBy(x => -x.Difference).ThenBy(x => x.Code,StringComparer.Ordinal).ToArray());
        var ranked = new List<(Candidate Surplus,ScoredMatch[] Matches)>();
        foreach (var surplus in candidates.Where(x => x.Difference > 0)){
            cancellationToken.ThrowIfCancellationRequested();
            if (!negatives.TryGetValue((surplus.UnitId,surplus.Type),out var group)) continue;
            var low = surplus.Difference * 0.75m;
            var high = surplus.Difference * 1.25m;
            var matches = new List<ScoredMatch>();
            foreach (var deficit in group){
                var quantity = -deficit.Difference;
                if (quantity < low) continue;
                if (quantity > high) break;
                if (surplus.ItemId == deficit.ItemId) continue;
                var similarity = Similarity(surplus,deficit);
                if (similarity <= 0m) continue;
                matches.Add(new ScoredMatch{Deficit = deficit,Similarity = similarity,Gap = Math.Abs(surplus.Difference - quantity)});
            }
            var best = matches.OrderByDescending(x => x.Similarity).ThenBy(x => x.Gap / surplus.Difference)
                .ThenBy(x => x.Deficit.Code,StringComparer.Ordinal).ThenBy(x => x.Deficit.DetailId)
                .Take(MaxSuggestionsPerSurplus).ToArray();
            if (best.Length > 0) ranked.Add((surplus,best));
        }
        var ordered = ranked.SelectMany(g => g.Matches.Select(m => (Surplus:g.Surplus,Match:m)))
            .OrderByDescending(x => x.Surplus.Difference)
            .ThenByDescending(x => -x.Match.Deficit.Difference)
            .ThenBy(x => x.Match.Gap / x.Surplus.Difference)
            .ThenByDescending(x => x.Match.Similarity)
            .ThenBy(x => x.Surplus.DetailId).ThenBy(x => x.Match.Deficit.DetailId).ToList();
        var allCount = (long)ordered.Count;
        var offset = ((long)page - 1) * size;
        var items = new List<PotentialMatchPair>(all ? ordered.Count : size);
        var selected = all ? ordered.AsEnumerable() : ordered.Skip((int)Math.Min(offset,ordered.Count)).Take(size);
        foreach (var group in selected){
                var match = group.Match;
                var deficit = match.Deficit;
                items.Add(new PotentialMatchPair{
                    SurplusDetailId = group.Surplus.DetailId,DeficitDetailId = deficit.DetailId,
                    SurplusItemCode = group.Surplus.Code,SurplusItemName = group.Surplus.Name,SurplusItemName2 = group.Surplus.Name2,
                    DeficitItemCode = deficit.Code,DeficitItemName = deficit.Name,DeficitItemName2 = deficit.Name2,
                    SurplusQuantity = group.Surplus.Difference,DeficitQuantity = deficit.Difference,
                    QuantityGap = match.Gap,
                    DifferencePercent = Math.Round(match.Gap / group.Surplus.Difference * 100m,2),
                    UnitId = group.Surplus.UnitId,UnitNameArabic = group.Surplus.UnitArabic,
                    UnitNameEnglish = group.Surplus.UnitEnglish
                });
        }
        return new GetPotentialMatchesResponse{Items = items,MatchedDetailIds = ordered.SelectMany(x => new[]{x.Surplus.DetailId,x.Match.Deficit.DetailId}).Distinct().ToArray(),TotalCount = allCount,PageNumber = page,PageSize = size};
    }
}
