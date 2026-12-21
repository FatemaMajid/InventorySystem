using System.Globalization;
using InventorySystem.Application.Features.Inventory.ItemAnalysis;
using InventorySystem.Application.Features.Inventory.ItemAnalysis.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

// All dimensions, header, footer, font, colors and table cells come from the
// established InventoryPdfLayout shared by comparison and dashboard reports.
public sealed class ItemAnalysisPdfReport : IItemAnalysisPdfReport
{
    private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-US");

    private static byte[] Logo()
    {
        using var source = typeof(ItemAnalysisPdfReport).Assembly
            .GetManifestResourceStream("ReportPdfLogo.png")
            ?? throw new InvalidOperationException("The company report logo was not found.");
        using var stream = new MemoryStream();
        source.CopyTo(stream);
        return stream.ToArray();
    }

    private sealed record ReportItem(ClassifiedLine Classified, string Branch, string Store, string? Notes, bool Issue);

    private static string ItemKey(ReportItem row)
    {
        var code = row.Classified.Item.Code?.Trim();
        if (string.IsNullOrEmpty(code)) return "record:" + row.Classified.Item.DetailId;
        return "code:" + new string(code.Select(c => c switch
        {
            >= '٠' and <= '٩' => (char)('0' + (c - '٠')),
            >= '۰' and <= '۹' => (char)('0' + (c - '۰')),
            _ => c
        }).ToArray());
    }

    private static string DistinctText(IEnumerable<string?> values, string fallback = "—")
    {
        var lines = values.Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim()).Distinct(StringComparer.Ordinal);
        var text = string.Join("\n", lines);
        return text.Length == 0 ? fallback : text;
    }

    private static decimal? TotalValue(IEnumerable<ReportItem> rows, bool after)
    {
        decimal total = 0m;
        foreach (var row in rows)
        {
            var item = row.Classified.Item;
            var quantity = after ? item.Remaining : item.Before;
            var amount = after ? item.RemainingValue : item.BeforeValue;
            if (amount is null && quantity.GetValueOrDefault() != 0m) return null;
            total += amount.GetValueOrDefault();
        }
        return total;
    }

    public byte[] Generate(AnalysisSnapshot snapshot, ItemAnalysisPdfRequest request)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Year is < 1900 or > 9998 || request.Type is < 0 or > 2 ||
            request.DetailIds is null || request.DetailIds.Length > 60000 ||
            request.Mode is not ("details" or "sections" or "branches" or "executive"))
            throw new ArgumentException("Invalid report selection.");

        var ar = request.Arabic;
        string T(string arabic, string english) => ar ? arabic : english;
        var selected = request.DetailIds.Distinct().Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        var noteLookup = (request.Notes ?? [])
            .Where(x => x.Text?.Length <= 1400)
            .GroupBy(x => x.DetailId)
            .ToDictionary(x => x.Key, x => x.First().Text);
        var issues = (request.Issues ?? []).ToHashSet();
        var sessions = snapshot.Sessions.ToDictionary(s => s.Id);
        var branches = snapshot.Branches.ToDictionary(b => b.Id);
        var stores = snapshot.Stores.ToDictionary(s => s.Id);
        string Name(Location? l) => l is null ? "—" : ar || string.IsNullOrWhiteSpace(l.English) ? l.Arabic : l.English;
        var entries = snapshot.Items
            .Where(x => selected.ContainsKey(x.Item.DetailId))
            .Select(x =>
            {
                sessions.TryGetValue(x.Item.Session, out var session);
                var branch = session is not null && branches.TryGetValue(session.Branch, out var b) ? Name(b) : "—";
                var store = session is not null && stores.TryGetValue(session.Store, out var s) ? Name(s) : "—";
                return new ReportItem(x, branch, store, noteLookup.GetValueOrDefault(x.Item.DetailId), issues.Contains(x.Item.DetailId));
            })
            .OrderBy(x => selected[x.Classified.Item.DetailId])
            .ToArray();

        var amount = TotalValue(entries, false);
        var remainingValue = TotalValue(entries, true);
        var itemsByCode = entries.GroupBy(ItemKey, StringComparer.Ordinal).ToArray();
        var unique = itemsByCode.Length;
        var mixed = entries.Select(x => x.Classified.Item.Unit ?? string.Empty).Distinct().Take(2).Count() > 1;
        var before = entries.Sum(x => x.Classified.Item.Before ?? 0m);
        var remaining = entries.Sum(x => x.Classified.Item.Remaining ?? 0m);
        var grouped = entries.GroupBy(x => request.Mode == "sections" ? snapshot.Guide.Main.FirstOrDefault(m => m.Code == x.Classified.Main)?.Name ?? x.Classified.Main : x.Branch).ToArray();
        var noteCount = itemsByCode.Count(group => group.Any(row => row.Issue));
        string Num(decimal n) => n.ToString("#,##0.##", Numbers);
        string Qty(decimal n) => mixed ? "—" : Quantity(n);
        string Quantity(decimal n) => n.ToString("#,##0.###", Numbers);
        string ValueOrDash(decimal? value) => value.HasValue ? Num(value.Value) : "—";
        string Chosen<TKey>(IEnumerable<TKey>? wanted, IReadOnlyDictionary<TKey, Location> lookup, string all) where TKey : notnull
        {
            var ids = wanted?.Distinct().ToArray() ?? [];
            if (ids.Length == 0) return all;
            var values = ids.Where(lookup.ContainsKey).Select(id => Name(lookup[id])).ToArray();
            return values.Length > 4 ? $"{values.Length} {T("محدد", "selected")}" : string.Join("، ", values);
        }
        var branchHeading = Chosen(request.BranchIds, branches, T("جميع الفروع", "All branches"));
        var storeHeading = Chosen(request.StoreIds, stores, T("جميع المستودعات", "All warehouses"));
        var mainLookup = snapshot.Guide.Main.ToDictionary(x => x.Code, x => x.Name);
        var subLookup = snapshot.Guide.Sub.ToDictionary(x => x.Code, x => x.Name);
        string Labels(IEnumerable<string>? codes, IReadOnlyDictionary<string, string> lookup) =>
            codes is null || !codes.Any() ? T("الكل", "All") :
            string.Join("، ", codes.Distinct().Take(4).Select(x => lookup.GetValueOrDefault(x, x))) +
            (codes.Distinct().Count() > 4 ? " …" : "");
        var title = T("تقرير تحليل الأصناف", "Item Analysis Report") + $" — {request.Year}";
        var type = request.Type switch
        {
            1 => T("نصف سنوي", "Semiannual"),
            2 => T("سنوي", "Annual"),
            _ => T("الأحدث من النوعين", "Latest of both types")
        };
        var date = DateTimeOffset.Now;
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();
        var logo = Logo();

        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A3.Landscape());
            if (ar) page.ContentFromRightToLeft();
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontFamily(InventoryPdfLayout.Font, "DejaVu Sans")
                .FontSize(12).Bold().FontColor(Colors.Black));
            InventoryPdfLayout.Frame(page);
            page.Header().Column(header => InventoryPdfLayout.Header(header, logo, title, branchHeading));
            page.Footer().Element(footer => InventoryPdfLayout.Footer(footer,
                InventoryPdfLayout.FooterDate(date, ar), T("صفحة", "Page"),
                T("من", "of"), T("شعبة الحاسبة والتدقيق", "IT and Audit")));
            page.Content().Column(content =>
            {
                InventoryPdfLayout.InventoryInfo(content, T("معلومات الجرد", "Inventory information"),
                    (T("السنة", "Year"), request.Year.ToString()),
                    (T("نوع الجرد", "Inventory Type"), type),
                    (T("الفرع", "Branch"), branchHeading),
                    (T("المستودع", "Warehouse"), storeHeading),
                    (T("الصنف الرئيسي", "Main category"), Labels(request.MainCodes, mainLookup)),
                    (T("الصنف الثانوي", "Subcategory"), Labels(request.SubCodes, subLookup)));

                content.Item().PaddingTop(10).Background(InventoryPdfLayout.SectionColor)
                    .Padding(5).Text(T("إجماليات نتائج الفلترة", "Filtered results summary")).Bold().FontSize(18);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { for (var i = 0; i < 4; i++) c.RelativeColumn(); });
                    var values = new (string Label, string Value)[]
                    {
                        (T("عدد الأصناف", "Items"), Num(unique)),
                        (T("سجلات الأصناف", "Item records"), Num(entries.Length)),
                        (T("قبل الجرد", "Before count"), Qty(before)),
                        (T("المتبقي", "Remaining"), Qty(remaining)),
                        (T("فرق الكمية", "Quantity difference"), Qty(remaining - before)),
                        (T("القيمة قبل الجرد", "Value before"), ValueOrDash(amount)),
                        (T("قيمة المتبقي", "Remaining value"), ValueOrDash(remainingValue)),
                        (T("فرق القيمة", "Value difference"), remainingValue.HasValue && amount.HasValue ? InventoryPdfLayout.SignedNumber(remainingValue.Value - amount.Value) : "—"),
                        (T("تحتاج مراجعة", "Needs review"), Num(noteCount)),
                    };
                    foreach (var metric in values)
                    {
                        InventoryPdfLayout.TableHeader(table.Cell()).Column(col =>
                        {
                            col.Item().Text(metric.Label).FontSize(11);
                            col.Item().PaddingTop(4).Text(metric.Value).FontSize(14).Bold();
                        });
                    }
                });
                content.Item().PaddingTop(12).Background(InventoryPdfLayout.SectionColor)
                    .Padding(5).Text(request.Mode == "sections" ? T("ملخص الأقسام", "Category summary") : T("توزيع الأصناف حسب الفروع", "Distribution across branches")).Bold().FontSize(16);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(2.4f);
                        c.RelativeColumn(1.1f);
                        c.RelativeColumn(1.2f);
                        c.RelativeColumn(1.2f);
                        c.RelativeColumn(1.6f);
                        c.RelativeColumn(1.6f);
                    });
                    table.Header(header =>
                    {
                        foreach (var name in new[] { request.Mode == "sections" ? T("القسم", "Category") : T("الفرع", "Branch"), T("الأصناف", "Items"),
                            T("قبل الجرد", "Before"), T("المتبقي", "Remaining"),
                            T("القيمة قبل الجرد", "Value before"), T("قيمة المتبقي", "Remaining value") })
                            InventoryPdfLayout.TableHeader(header.Cell()).Text(name).Bold().FontSize(11);
                    });
                    var i = 0;
                    foreach (var branch in grouped)
                    {
                        var groupMixed = branch.Select(x => x.Classified.Item.Unit ?? "").Distinct().Take(2).Count() > 1;
                        var data = new[]
                        {
                            branch.Key,
                            Num(branch.Select(ItemKey).Distinct(StringComparer.Ordinal).Count()),
                            groupMixed ? "—" : Quantity(branch.Sum(x => x.Classified.Item.Before ?? 0)),
                            groupMixed ? "—" : Quantity(branch.Sum(x => x.Classified.Item.Remaining ?? 0)),
                            ValueOrDash(TotalValue(branch, false)),
                            ValueOrDash(TotalValue(branch, true))
                        };
                        foreach (var value in data)
                            InventoryPdfLayout.TableBody(table.Cell(), (++i / 6) % 2 == 0, vertical: 3)
                                .Text(value).FontSize(11);
                    }
                });

                if (request.Mode != "details" || entries.Length == 0) return;
                // Continue on the available page to avoid sparse summary pages.

                content.Item().PaddingBottom(8).Background(InventoryPdfLayout.SectionColor)
                    .Padding(5).Text(T("تفاصيل الأصناف والملاحظات", "Item details and review notes")).FontSize(17).Bold();
                content.Item().Table(table =>
                {
                    float[] widths = [24, 77, 116, 79, 87, 90, 145, 39, 52, 52, 78, 78, 205];
                    table.ColumnsDefinition(c =>
                    {
                        foreach (var width in widths) c.RelativeColumn(width);
                    });
                    table.Header(header =>
                    {
                        foreach (var label in new[] { "#", T("رقم الصنف", "Code"),
                            T("اسم الصنف", "Name"), T("الاسم الثاني", "Other name"),
                            T("التصنيف حسب شجرة الأصناف", "Category by item tree"), T("التصنيف حسب تصنيف الأصناف", "Category by item classification"), T("الفرع / المستودع", "Branch / warehouse"),
                            T("الوحدة", "Unit"), T("قبل الجرد", "Before"),
                            T("المتبقي", "Remaining"), T("القيمة قبل", "Value before"),
                            T("قيمة المتبقي", "Remaining value"), T("الملاحظات وسبب المراجعة", "Notes and review reason") })
                        {
                            InventoryPdfLayout.TableHeader(header.Cell()).Text(label).FontSize(11).Bold();
                        }
                    });
                    var index = 0;
                    foreach (var itemGroup in itemsByCode)
                    {
                        var item = itemGroup.First().Classified.Item;
                        var hasIssue = itemGroup.Any(row => row.Issue);
                        var note = DistinctText(itemGroup.SelectMany(row =>
                            (row.Notes ?? "").Split('•', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)),
                            "—");
                        var locations = DistinctText(itemGroup.GroupBy(row => row.Branch)
                            .Select(branch => branch.Key + "\n" + string.Join("\n",
                                branch.Select(row => row.Store).Distinct(StringComparer.Ordinal))));
                        var units = itemGroup.Select(row => row.Classified.Item.Unit ?? "—")
                            .Distinct(StringComparer.Ordinal).Take(2).ToArray();
                        var oneUnit = units.Length == 1;
                        var fields = new[]
                        {
                            (++index).ToString(Numbers), item.Code,
                            DistinctText(itemGroup.Select(row => row.Classified.Item.Name)),
                            DistinctText(itemGroup.Select(row => row.Classified.Item.Alias)),
                            DistinctText(itemGroup.Select(row => subLookup.GetValueOrDefault(row.Classified.Sub ?? "",
                                mainLookup.GetValueOrDefault(row.Classified.Main, "—")))),
                            DistinctText(itemGroup.Select(row => row.Classified.Item.Category)), locations,
                            oneUnit ? units[0] : T("وحدات مختلفة", "Mixed units"),
                            oneUnit ? Quantity(itemGroup.Sum(row => row.Classified.Item.Before ?? 0m)) : "—",
                            oneUnit ? Quantity(itemGroup.Sum(row => row.Classified.Item.Remaining ?? 0m)) : "—",
                            ValueOrDash(TotalValue(itemGroup, false)), ValueOrDash(TotalValue(itemGroup, true)), note
                        };
                        // A single full-width cell makes pagination a decision for the whole item.
                        // Only a record taller than a full page may continue onto another page.
                        var alternate = index % 2 == 0;
                        table.Cell().ColumnSpan((uint)widths.Length).PreventPageBreak().Row(row =>
                        {
                            for (var column = 0; column < fields.Length - 1; column++)
                            {
                                var cell = row.RelativeItem(widths[column]);
                                InventoryPdfLayout.TableBody(cell, alternate, vertical: 5)
                                    .Text(fields[column]).FontSize(10.5f).LineHeight(1.35f);
                            }

                            var colon = note.IndexOf(':');
                            var reason = colon > 0 ? note[..colon] : note;
                            InventoryPdfLayout.TableBody(row.RelativeItem(widths[^1]), alternate, vertical: 5)
                                .Text(text =>
                                {
                                    var leading = text.Span(reason).Bold().FontColor(Colors.Black).FontSize(10.5f);
                                    if (hasIssue) leading.BackgroundColor("#FFF4CC");
                                    if (colon > 0) text.Span(note[colon..]).FontColor(Colors.Black).FontSize(10.5f);
                                });
                        });
                    }
                });
            });
        })).GeneratePdf();
    }
}
