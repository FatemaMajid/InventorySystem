using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using InventorySystem.Infrastructure.Reports;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ClosedXML.Excel;

// Isolated report renderer: no API, database, or server connection.
QuestPDF.Settings.EnableDebugging = true;
if (OperatingSystem.IsWindows())
{
    // Staging has Cairo; use local Arial aliases for a Windows layout smoke test.
    // This does not affect the actual application or install any fonts.
    foreach(var family in new[]{"Cairo","DejaVu Sans"})
    foreach(var file in new[]{"arial.ttf","arialbd.ttf"})
    {
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),file);
        if(File.Exists(path)) { using var font=File.OpenRead(path); FontManager.RegisterFontWithCustomName(family,font); }
    }
}
var render=typeof(DashboardExportService).GetMethod("ExecutivePdf",BindingFlags.NonPublic|BindingFlags.Static)
    ?? throw new InvalidOperationException("ExecutivePdf method not found");
var flags112=BindingFlags.NonPublic|BindingFlags.Static;
var compare112=typeof(DashboardExportService).GetMethod("ComparisonAmount",flags112)!;
var highlight112=typeof(DashboardExportService).GetMethod("NetComparisonHighlight",flags112)!;
foreach(var (key,value,expected) in new[]{("quantityIncrease",125m,"+125"),("quantityDecrease",125m,"-125"),("quantityDecrease",-125m,"-125"),("quantityDecrease",0m,"0"),("valueDifference",1234.5m,"+1,234.5"),("valueDifference",-1234.5m,"-1,234.5"),("valueDifference",0m,"0"),("quantityBefore",125m,"125")}){
    if((string?)compare112.Invoke(null,new object[]{key,value})!=expected)throw new InvalidOperationException("Rev11.2 amount formatting: "+key);
}
foreach(var (value,expected) in new (decimal,string?)[]{(-1m,"#F8D9D9"),(1m,"#BCE9CD"),(0m,null)}){
    if((string?)highlight112.Invoke(null,new object[]{value})!=expected)throw new InvalidOperationException("Rev11.2 highlight direction");
}
Console.WriteLine("Rev11.2 signed amount and highlight regression: 11/11 PASS");
var output=args.Length>0?args[0]:Directory.GetCurrentDirectory();
Directory.CreateDirectory(output);
// Fix2 regression: render the exact header SVG at both production ribbon widths.
QuestPDF.Settings.License=LicenseType.Community;
var ribbonSvg=typeof(DashboardExportService).GetMethod("ExecutiveTitleRibbonSvg",BindingFlags.NonPublic|BindingFlags.Static)
    ?? throw new InvalidOperationException("ExecutiveTitleRibbonSvg method not found");
foreach(var ribbonWidth in new[]{645,830}){
    var svg=(string)ribbonSvg.Invoke(null,new object[]{ribbonWidth})!;
    var bytes=Document.Create(root=>root.Page(page=>{
        page.Size(PageSizes.A3.Landscape());page.Margin(18);
        page.Content().AlignCenter().Width(ribbonWidth).Height(37).Layers(layers=>{
            layers.PrimaryLayer().Svg(svg);
            layers.Layer().AlignCenter().AlignMiddle().Text("Inventory report 2026").FontSize(16).Bold();
        });
    })).GeneratePdf();
    if(Regex.Matches(Encoding.Latin1.GetString(bytes),@"/Type\s*/Page\b").Count!=1)throw new InvalidOperationException("Ribbon regression must produce one page");
    Console.WriteLine($"Executive title ribbon {ribbonWidth}x37: PASS");
}
// Rev11.4: check the actual PDF page boxes, not just the selected C# enum.
void CheckExecutiveA4(byte[] pdf,string name){
    var boxes=Regex.Matches(Encoding.Latin1.GetString(pdf),@"/MediaBox\s*\[\s*([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s*\]");
    if(boxes.Count==0)throw new InvalidOperationException(name+": PDF MediaBox missing");
    foreach(Match box in boxes){
        double D(int i)=>double.Parse(box.Groups[i].Value,System.Globalization.CultureInfo.InvariantCulture);
        if(Math.Abs((D(3)-D(1))-841.89)>1.5 || Math.Abs((D(4)-D(2))-595.28)>1.5)
            throw new InvalidOperationException(name+": not A4 landscape: "+box.Value);
    }
}
var arabicNames=new[]{"الغزالية","الميكانيك","الجمعية","حي الحسين","العامرية","السيدية","الموصل","سامراء","تكريت","الشعب","حي أور","الفرع الثاني عشر","الفرع الثالث عشر","الفرع الرابع عشر"};
JsonElement Totals(decimal up,decimal down)=>JsonSerializer.SerializeToElement(new {
    count=26113,quantityBefore=543553.04m,quantityAfter=559187.04m,quantityIncrease=89944m,quantityDecrease=74310m,
    valueBefore=3371589136.78m,valueAfter=3371589136.78m+up-down,valueDifference=up-down,valueIncrease=up,valueDecrease=down
});
var categories=JsonSerializer.SerializeToElement(new {
    match=new{count=8445},increase=new{count=5694},decrease=new{count=5812},newlyCounted=new{count=1813},fullyDepleted=new{count=4349},
    priceChanged=new{count=166},offsetting=new{count=220},doubled=new{count=1205},unitNotDefined=new{count=787}
});
foreach(var ar in new[]{true,false})
foreach(var size in new[]{0,1,2,4,6,8,9,11,14})
foreach(var mode in size==14?new[]{"mixed","increase-only","decrease-only","zero"}:new[]{"mixed"})
{
    var locations=Enumerable.Range(0,size).Select(i=>{
        decimal up=mode is "decrease-only" or "zero"?0m:i%5==0&&mode=="mixed"?0m:1234567.89m*(i+1);
        decimal down=mode is "increase-only" or "zero"?0m:i%4==0&&mode=="mixed"&&size>1?0m:3456789.12m*(i+1);
        return (Label:ar?"فرع "+arabicNames[i]:"Branch "+(i+1),Totals:Totals(up,down));
    }).ToArray();
    var totals=Totals(locations.Sum(x=>x.Totals.GetProperty("valueIncrease").GetDecimal()),locations.Sum(x=>x.Totals.GetProperty("valueDecrease").GetDecimal()));
    var name=$"ExecutiveSmoke_{(ar?"AR":"EN")}_{size}_{mode}";
    Console.WriteLine($"Rendering {name}...");
    try {
        var pdf=(byte[])render.Invoke(null,new object[]{ar,2026,ar?"جرد نصف سنوي":"Semi-annual inventory","25-11-2026 — 30-11-2026",(ar?"جميع الفروع":"All branches",ar?"جميع المستودعات":"All warehouses"),size,size,totals,categories,locations,
            new[]{ar?"مستودع محتسب بإجماليات صفر.":"Warehouse included with zero totals."}})!;
        if(!Encoding.ASCII.GetString(pdf,0,Math.Min(5,pdf.Length)).StartsWith("%PDF-"))throw new InvalidOperationException("Invalid PDF header");
        // QuestPDF/Skia emits a /Type /Page entry for each page (not /Pages).
        var pages=Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count;
        if(pages!=2)throw new InvalidOperationException($"Expected two PDF pages, found {pages}");
        CheckExecutiveA4(pdf,name);
        File.WriteAllBytes(Path.Combine(output,name+".pdf"),pdf);
        Console.WriteLine($"{name}: PASS (2 pages)");
    } catch(TargetInvocationException ex) when(ex.InnerException!=null) {
        Console.Error.WriteLine($"{name}: FAIL: {ex.InnerException}"); throw;
    }
}

// Rev11.1: dense 14-location combined scope, including long data notices.
foreach(var ar in new[]{true,false}){
    var locations=Enumerable.Range(0,14).Select(i=>(Label:ar?"فرع "+arabicNames[i]:"Branch "+(i+1),Totals:Totals(12345678.91m*(i+1),23456789.12m*(i+1)))).ToArray();
    var totals=Totals(locations.Sum(x=>x.Totals.GetProperty("valueIncrease").GetDecimal()),locations.Sum(x=>x.Totals.GetProperty("valueDecrease").GetDecimal()));
    var notes=Enumerable.Range(0,3).Select(i=>ar?"فرع "+arabicNames[i]+" — توجد أصناف قبل الجرد ولا توجد أصناف بعده.":"Branch "+(i+1)+" — Items exist before inventory but none after inventory.").ToArray();
    var pdf=(byte[])render.Invoke(null,new object[]{ar,2026,ar?"سنوي ونصف سنوي":"Annual and semiannual","01-06-2026 — 12-12-2026",(ar?"جميع الفروع":"All branches",ar?"جميع المستودعات":"All warehouses"),14,28,totals,categories,locations,notes})!;
    var pages=Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count;
    if(pages!=2)throw new InvalidOperationException($"Rev11.1 dense combined expected 2 pages, found {pages}");
    var name=$"ExecutiveRev11_1_Combined14_{(ar?"AR":"EN")}";
    CheckExecutiveA4(pdf,name);
    File.WriteAllBytes(Path.Combine(output,name+".pdf"),pdf);
    Console.WriteLine($"{name}: PASS (2 pages)");
}

// Batch13.39: real shared rule engine + new report renderer, no live database.
var zeroMetrics=new InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryRecommendationMetrics(0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0);
var evaluate=InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryRecommendations.Evaluate;
void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
Check(evaluate(zeroMetrics).Length==0,"Empty scope must not produce false warnings");
Check(evaluate(zeroMetrics with {EmptySessions=1}).Any(x=>x.Code=="incomplete"&&x.Priority=="high"),"Empty-session rule");
Check(evaluate(zeroMetrics with {Count=100,Matched=100,BeforeValue=10000,IncreaseValue=300,DecreaseValue=300}).Any(x=>x.Code=="financial"&&x.Priority=="high"),"Gross variance with zero net");
Check(evaluate(zeroMetrics with {Count=100,Matched=100,BeforeValue=0,IncreaseValue=100}).Any(x=>x.Code=="financial"&&x.EvidenceEn.Contains("unavailable")),"Zero denominator");
Check(evaluate(zeroMetrics with {Count=100,Matched=100,PriceChanged=10}).Single().Code=="price","Price-change recommendation independent of quantity");
Check(evaluate(zeroMetrics with {Count=100,Matched=100}).Length==0,"No false warnings for matched scope");
var recRender=typeof(DashboardExportService).GetMethod("RecommendationsPdf",BindingFlags.NonPublic|BindingFlags.Static)??throw new InvalidOperationException("RecommendationsPdf not found");
var advice=evaluate(zeroMetrics with {Count=100,Matched=30,BeforeValue=100000,NetValue=-5000,IncreaseValue=10000,DecreaseValue=15000,IncreaseQuantity=10,DecreaseQuantity=15,PriceChanged=12,Doubled=5,Offsetting=2,UnitNotDefined=1,NewlyCounted=4,FullyDepleted=3,EmptySessions=1});
var jsonOptions=new JsonSerializerOptions(JsonSerializerDefaults.Web);
foreach(var ar in new[]{true,false})
foreach(var size in new[]{0,1,14}){
    var sampleTotals=Totals(10000,15000);
    var bs=Enumerable.Range(1,size).Select(i=>new {branchId=i,branchName="فرع "+arabicNames[i-1],branchNameEnglish="Branch "+i,totals=sampleTotals,recommendations=advice}).ToArray();
    var ss=Enumerable.Range(1,size).SelectMany(i=>Enumerable.Range(1,2).Select(j=>new {branchId=i,storeId=j,storeName="مستودع "+j,storeNameEnglish="Warehouse "+j,inventoryDate=new DateTime(2026,12,8),totals=sampleTotals,recommendations=advice})).ToArray();
    var payload=JsonSerializer.SerializeToElement(new {branches=bs,sessions=ss,totals=sampleTotals,categories,recommendations=advice},jsonOptions);
    var pdf=(byte[])recRender.Invoke(null,new object[]{ar,2026,ar?"جرد سنوي":"Annual inventory",(ar?"جميع الفروع":"All branches",ar?"جميع المستودعات":"All warehouses"),payload,false})!;
    Check(Encoding.ASCII.GetString(pdf,0,5)=="%PDF-","Invalid recommendations PDF");
    Check(Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count>=1,"Empty recommendations PDF");
    File.WriteAllBytes(Path.Combine(output,$"RecommendationsSmoke_{(ar?"AR":"EN")}_{size}.pdf"),pdf);
    Console.WriteLine($"RecommendationsSmoke {(ar?"AR":"EN")} {size}: PASS");
    if(size==1){
        var individual=(byte[])recRender.Invoke(null,new object[]{ar,2026,ar?"جرد سنوي":"Annual inventory",(ar?"فرع الغزالية":"Branch 1",ar?"المعرض":"Showroom"),payload,true})!;
        Check(Encoding.ASCII.GetString(individual,0,5)=="%PDF-","Invalid individual recommendations PDF");
        File.WriteAllBytes(Path.Combine(output,$"IndividualRecommendationsSmoke_{(ar?"AR":"EN")}.pdf"),individual);
    }
}

// Batch13.40: shared analytical document, exact ratios and proposed priorities.
{
    var referenceTotals=new {count=14917,matchedItemCount=7181,quantityBefore=227321m,quantityAfter=216441.19m,quantityIncrease=15769m,quantityDecrease=26648.81m,valueBefore=1610332870.48m,valueAfter=1555992423.70m,valueDifference=-54340446.78m,valueIncrease=93576459.53m,valueDecrease=147916906.31m,increasedPriceItemCount=368,decreasedPriceItemCount=29};
    var branch=new{branchId=1,branchName="فرع تجريبي",branchNameEnglish="Test branch",totals=referenceTotals,recommendations=advice};
    var warehouse=new{id=1,branchId=1,storeId=1,branchName="فرع تجريبي",branchNameEnglish="Test branch",storeName="مستودع تجريبي",storeNameEnglish="Test warehouse",inventoryType="Annual",inventoryDate=new DateTime(2026,12,12),dataState="AfterEmpty",totals=referenceTotals,recommendations=advice};
    var data=JsonSerializer.SerializeToElement(new{totals=referenceTotals,categories=new {match=new {count=7181}},branches=new[]{branch},sessions=new[]{warehouse},recommendations=advice},jsonOptions);
    var docs=InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryAnalysisReport.BuildBoth(data);
    Check(docs.Ar.Sections[0].Key=="summary","Reference-first report");
    Check(docs.En.Sections.Single(x=>x.Key=="plan").Rows.All(x=>x.Length==4&&x.All(v=>!string.IsNullOrWhiteSpace(v))),"Action scope owner and completion evidence");
    Check(docs.En.Sections.Single(x=>x.Key=="warehouses").Rows.Length==1,"Consolidated warehouse findings");
    Check(docs.En.Sections.Single(x=>x.Key=="warehouses").Headers.Length==3,"Warehouse required action column");
    Check(docs.En.Sections.Single(x=>x.Key=="indicators").Headers.Length==4,"Indicator recommendation column");
    Check(docs.En.Sections.Single(x=>x.Key=="plan").Rows.Length<=5,"Compact corrective schedule");
    Check(!docs.En.Sections.Any(x=>x.Key=="examples"||x.Key=="distribution"),"No redundant detailed tables");
    Check(docs.Ar.PeriodStart=="2026-12-12"&&docs.Ar.PeriodEnd=="2026-12-12","Structured analysis period");
    Check(docs.Ar.Sections.Select(x=>x.Key).Contains("targets"),"Analysis target table");
    Check(docs.En.Sections.Single(x=>x.Key=="summary").Paragraphs[0].Contains("7,736"),"Unmatched count");
    Check(docs.En.Sections.Single(x=>x.Key=="status").Paragraphs[0].Contains("241,493,365.84"),"Exact gross variance");
    Check(docs.En.Sections.Single(x=>x.Key=="targets").Rows[0][1]=="48.14%","Matching ratio");
    Check(docs.En.Sections.Single(x=>x.Key=="targets").Rows[1][1]=="15%","Gross variance rate");
    Check(docs.En.Decisions.Any(x=>x.Contains("Test warehouse")),"Dynamic warehouse decision");
    Check(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryAnalysisReport.Ratio(20m,0m)==null,"Zero denominator unavailable");
    Check(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryAnalysisReport.Priority(30m,0m,95m,false,false)=="urgent","Gross drives urgent despite zero net");
    Check(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryAnalysisReport.Priority(1m,0m,95m,false,false)=="routine","Low-risk routine review");
    Check(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.InventoryAnalysisReport.Priority(0m,0m,100m,true,false)=="urgent","Incomplete data takes priority");
    foreach(var lang in new[]{true,false}){
        var payload=JsonSerializer.SerializeToElement(new{totals=referenceTotals,categories=new {match=new {count=7181}},branches=new[]{branch},sessions=new[]{warehouse},recommendations=advice,analysis=docs},jsonOptions);
        var pdf=(byte[])recRender.Invoke(null,new object[]{lang,2026,lang?"سنوي":"Annual",(lang?"فرع تجريبي":"Test branch",lang?"مستودع تجريبي":"Test warehouse"),payload,false})!;
        Check(Encoding.ASCII.GetString(pdf,0,5)=="%PDF-","Shared analysis PDF");
        File.WriteAllBytes(Path.Combine(output,$"Batch1340_Analysis_{(lang?"AR":"EN")}.pdf"),pdf);
    }
    Console.WriteLine("Batch13.40 analytical document and PDF smoke: PASS");
}

// Rev7: verify that both inventory types survive the location deduplication.
var annual=InventorySystem.Domain.Enums.InventoryType.Annual;
var semi=InventorySystem.Domain.Enums.InventoryType.SemiAnnual;
InventorySystem.Domain.Entities.InventorySession Session(int id,int branch,int store,InventorySystem.Domain.Enums.InventoryType type,int month)=>new(){Id=id,BranchId=branch,StoreId=store,InventoryType=type,InventoryDate=new DateTime(2026,month,1)};
var selected=InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.GetConsolidatedDashboardQueryHandler.LatestSessions(new[]{Session(1,1,10,semi,5),Session(2,1,10,semi,6),Session(3,1,10,annual,12),Session(4,1,10,annual,12),Session(5,1,11,annual,12),Session(6,2,20,semi,6)});
Check(selected.Select(x=>x.Id).OrderBy(x=>x).SequenceEqual(new[]{2,4,5,6}),"Combined scope must retain newest session per branch, store and type");
foreach(var ar in new[]{true,false}){
    var type=ar?"سنوي ونصف سنوي":"Annual and semiannual";
    var sampleTotals=Totals(10000,15000);
    var locations=new[]{(ar?"فرع الجمعية":"Branch 1",sampleTotals)};
    var combinedPdf=(byte[])render.Invoke(null,new object[]{ar,2026,type,"01-06-2026 — 01-12-2026",(ar?"فرع الجمعية":"Branch 1",ar?"جميع المستودعات":"All warehouses"),1,2,sampleTotals,categories,locations,Array.Empty<string>()})!;
    Check(Regex.Matches(Encoding.Latin1.GetString(combinedPdf),@"/Type\s*/Page\b").Count==2,"Combined executive report must have exactly two pages");
    CheckExecutiveA4(combinedPdf,"Combined executive");
    File.WriteAllBytes(Path.Combine(output,$"CombinedExecutive_{(ar?"AR":"EN")}.pdf"),combinedPdf);
    var bs=new[]{new{branchId=1,branchName="فرع الجمعية",branchNameEnglish="Branch 1",totals=sampleTotals,recommendations=advice}};
    var ss=new[]{new{branchId=1,storeId=1,storeName="المخزن",storeNameEnglish="Warehouse",inventoryDate=new DateTime(2026,12,1),inventoryType="Annual",combinedTypes=true,totals=sampleTotals,recommendations=advice},new{branchId=1,storeId=1,storeName="المخزن",storeNameEnglish="Warehouse",inventoryDate=new DateTime(2026,6,1),inventoryType="SemiAnnual",combinedTypes=true,totals=sampleTotals,recommendations=advice}};
    var typeTotals=new[]{new{inventoryType="Annual",sessionCount=1,totals=sampleTotals},new{inventoryType="SemiAnnual",sessionCount=1,totals=sampleTotals}};
    var payload=JsonSerializer.SerializeToElement(new{branches=bs,sessions=ss,totals=sampleTotals,categories,recommendations=advice,combinedTypes=true,typeTotals},jsonOptions);
    var recommendations=(byte[])recRender.Invoke(null,new object[]{ar,2026,type,(ar?"فرع الجمعية":"Branch 1",ar?"جميع المستودعات":"All warehouses"),payload,false})!;
    Check(Encoding.ASCII.GetString(recommendations,0,5)=="%PDF-","Combined recommendations PDF");
    File.WriteAllBytes(Path.Combine(output,$"CombinedRecommendations_{(ar?"AR":"EN")}.pdf"),recommendations);
}
Console.WriteLine("Combined session selection and PDF smoke: PASS");

// Rev8 print checks: real Excel style application and dense representative PDF table.
using(var printBook=new XLWorkbook()){
    var sheet=printBook.Worksheets.Add("Print QA");
    sheet.Cell("A10").Value=-123456789.12m;
    sheet.Cell("A10").Style.Font.FontColor=XLColor.Red;
    sheet.Cell("A10").Style.NumberFormat.Format="#,##0.00;[Red]-#,##0.00";
    var apply=typeof(DashboardExportService).Assembly.GetType("InventorySystem.Infrastructure.Reports.InventoryPrintExcel")!.GetMethod("Apply",BindingFlags.NonPublic|BindingFlags.Static)!;
    apply.Invoke(null,new object[]{printBook});
    Check(sheet.Cell("A10").GetValue<decimal>()==-123456789.12m,"Excel numeric value unchanged");
    Check(sheet.Cell("A10").Style.Font.Bold && sheet.Cell("A10").Style.Font.FontSize>=15,"Excel numeric bold and enlarged");
    Check(sheet.Cell("A10").Style.Font.FontColor.Equals(XLColor.Black) && !sheet.Cell("A10").Style.NumberFormat.Format.Contains("[Red]"),"Excel negative number black");
    printBook.SaveAs(Path.Combine(output,"PrintExcel_Rev8.xlsx"));
}
var tableRender=typeof(DashboardExportService).GetMethod("PdfData",BindingFlags.NonPublic|BindingFlags.Static)!;
foreach(var ar in new[]{true,false}){
    var headers=Enumerable.Range(1,17).Select(i=>ar?"المؤشر "+i:"Metric "+i).ToArray();
    var rows=Enumerable.Range(1,8).Select(i=>Enumerable.Range(1,17).Select(j=>(object?)(j<6?(object)(ar?"اسم الصنف "+i:"Item "+i):(-12345678.12m*i))).ToArray()).ToArray();
    var bytes=Document.Create(root=>root.Page(page=>{
        page.Size(QuestPDF.Helpers.PageSizes.A3.Landscape());page.Margin(30);
        if(ar)page.ContentFromRightToLeft();
        page.DefaultTextStyle(x=>x.FontFamily("Cairo","DejaVu Sans").FontSize(15).Bold());
        page.Content().Column(c=>tableRender.Invoke(null,new object?[]{c,ar?"اختبار جدول الطباعة":"Print table QA",headers,rows,ar,null,true,false,null,null}));
    })).GeneratePdf();
    Check(bytes.Length>1000,"Print table generated");
    File.WriteAllBytes(Path.Combine(output,$"PrintTable_Rev8_{(ar?"AR":"EN")}.pdf"),bytes);
}
Console.WriteLine("Rev8 print layout smoke: PASS");

// Fix3: invoke the actual complete consolidated PDF renderer, not isolated table mocks.
var fullRender=typeof(DashboardExportService).GetMethod("RenderConsolidatedPdf",BindingFlags.NonPublic|BindingFlags.Static)??throw new InvalidOperationException("Full PDF renderer missing");
JsonElement FullTotals(int n)=>JsonSerializer.SerializeToElement(new {count=n*100,quantityBefore=n*1000m,quantityAfter=n*990m,quantityIncrease=n*20m,quantityDecrease=n*30m,priceSumBefore=n*100000m,priceSumAfter=n*99000m,valueBefore=n*1000000m,valueAfter=n*990000m,valueIncrease=n*20000m,valueDecrease=n*30000m,valueDifference=-n*10000m,increasedPriceItemCount=n,decreasedPriceItemCount=n,increasedItemCount=n,decreasedItemCount=n});
foreach(var ar in new[]{true,false})
foreach(var size in new[]{0,1,6,11,14})
foreach(var mode in new[]{"annual","semiannual","combined"}){
    var combined=mode=="combined";
    var kind=mode=="semiannual"?semi:annual;
    var q=new InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.GetConsolidatedDashboardQuery(2026,kind,size==1?1:null,null,null,CombineTypes:combined);
    var types=combined?new[]{annual,semi}:new[]{kind};
    var bs=Enumerable.Range(1,size).Select(i=>new{branchId=i,branchName="فرع "+arabicNames[i-1],branchNameEnglish="Branch "+i,totals=FullTotals(types.Length*2)}).ToArray();
    var ss=Enumerable.Range(1,size).SelectMany(i=>types.SelectMany(typ=>Enumerable.Range(1,2).Select(j=>new{branchId=i,storeId=i*10+j,branchName="فرع "+arabicNames[i-1],branchNameEnglish="Branch "+i,storeName="مستودع المعرض "+j,storeNameEnglish="Warehouse "+j,inventoryDate=new DateTime(2026,typ==annual?12:6,8),inventoryType=typ.ToString(),combinedTypes=combined,dataState=i==1&&j==2?"AfterEmpty":"Complete",totals=FullTotals(1)}))).ToArray();
    var tt=FullTotals(ss.Length);
    var cat=new[]{"match","increase","decrease","newlyCounted","fullyDepleted","priceChanged","unitNotDefined","offsetting","doubled"}.ToDictionary(k=>k,k=>FullTotals(k=="match"?ss.Length:0));
    var byType=types.Select(typ=>new{inventoryType=typ.ToString(),sessionCount=size*2,totals=FullTotals(size*2)}).ToArray();
    var payload=JsonSerializer.SerializeToElement(new{branches=bs,sessions=ss,totals=tt,categories=cat,combinedTypes=combined,typeTotals=byType},jsonOptions);
    var name=$"FullConsolidated_{(ar?"AR":"EN")}_{size}_{mode}";
    Console.WriteLine($"Rendering {name}...");
    try{
        var pdf=(byte[])fullRender.Invoke(null,new object[]{q,payload,ar,ar?"التقرير التجميعي للجرد 2026":"Consolidated inventory report 2026",(ar?"جميع الفروع":"All branches",ar?"جميع المستودعات":"All warehouses")})!;
        Check(Encoding.ASCII.GetString(pdf,0,5)=="%PDF-" && Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count>=1,"Invalid full consolidated PDF");
        File.WriteAllBytes(Path.Combine(output,name+".pdf"),pdf);
        Console.WriteLine(name+": PASS");
    }catch(TargetInvocationException ex) when(ex.InnerException!=null){Console.Error.WriteLine(name+": FAIL: "+ex.InnerException);throw;}
}

// Fix4: reproduce a short content area with all five statuses, an unclassified
// residual and the total row. The actual table renderer must paginate rather
// than fail a ShowEntire constraint. Both language paths are exercised.
var statusTable=typeof(DashboardExportService).GetMethod("PdfStatusTable",BindingFlags.NonPublic|BindingFlags.Static)
    ?? throw new InvalidOperationException("Status table renderer missing");
var statusRowsMethod=typeof(DashboardExportService).GetMethod("StatusRows",BindingFlags.NonPublic|BindingFlags.Static)
    ?? throw new InvalidOperationException("Status rows method missing");
var statusFixture=JsonSerializer.SerializeToElement(new[]{"increase","decrease","match","newlyCounted","fullyDepleted"}
    .Select((key,index)=>(key,values:FullTotals(index+1))).ToDictionary(x=>x.key,x=>x.values));
var totalsFixture=FullTotals(16);
var statusKeys=new[]{"count","quantityBefore","quantityAfter","priceSumBefore","priceSumAfter","valueBefore","valueAfter"};
var statusNumbers=statusKeys.Select(key=>totalsFixture.GetProperty(key).GetDecimal()).ToArray();
foreach(var ar in new[]{true,false}){
    var actualRows=(List<object?[]>)statusRowsMethod.Invoke(null,new object[]{statusFixture,statusNumbers,ar,false,true})!;
    Check(actualRows.Count==7,"Pagination fixture must include 5 statuses, residual and total");
    Check(actualRows[^1][0]?.ToString()==(ar?"الإجمالي":"Total"),"Total row preserved");
    for(var i=0;i<statusNumbers.Length;i++) Check((decimal)actualRows[^1][i+1]! ==statusNumbers[i],"Total value changed");
    Check(actualRows[2][2]==null && actualRows[2][7]==null,"Matched details must stay hidden");
    foreach (var detailed in new[] { true, false })
    {
        var name=$"StatusPagination_{(detailed ? "Fix4" : "Individual")}_{(ar?"AR":"EN")}";
        Console.WriteLine($"Rendering {name}...");
        var pdf=Document.Create(root=>root.Page(page=>{
            page.Size(PageSizes.A3.Landscape());page.Margin(30);
            if(ar)page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily("Cairo","DejaVu Sans").FontSize(17).Bold());
            // Deliberately restrict each page to much less than a complete 7-row table.
            page.Header().Height(360);
            page.Footer().Height(60);
            page.Content().Column(c=>statusTable.Invoke(null,new object[]{c,statusFixture,statusNumbers,ar,false,detailed,detailed}));
        })).GeneratePdf();
        var pageCount=Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count;
        Check(Encoding.ASCII.GetString(pdf,0,5)=="%PDF-" && pageCount>=2,"Status table must paginate across pages");
        File.WriteAllBytes(Path.Combine(output,name+".pdf"),pdf);
        Console.WriteLine($"{name}: PASS ({pageCount} pages)");
    }
}

// Rev11: verify the real consolidated chart section fits with the production-style header,
// and the four-indicator section remains together. No database or API required.
var differenceCharts=typeof(DashboardExportService).GetMethod("PdfDifferenceCharts",BindingFlags.NonPublic|BindingFlags.Static)!;
var consolidatedIndicators=typeof(DashboardExportService).GetMethod("PdfConsolidatedIndicators",BindingFlags.NonPublic|BindingFlags.Static)!;
var layout=typeof(DashboardExportService).Assembly.GetType("InventorySystem.Infrastructure.Reports.InventoryPdfLayout")!;
var headerMethod=layout.GetMethod("Header",BindingFlags.NonPublic|BindingFlags.Static)!;
var logoMethod=typeof(DashboardExportService).GetMethod("Logo",BindingFlags.NonPublic|BindingFlags.Static)!;
var footerMethod=typeof(DashboardExportService).GetMethod("ReportFooter",BindingFlags.NonPublic|BindingFlags.Static)!;
foreach(var ar in new[]{true,false})
foreach(var size in new[]{6,14}){
    var chartTotals=FullTotals(size);
    var chartLocations=Enumerable.Range(1,size).Select(i=>(ar?"فرع "+arabicNames[i-1]:"Branch "+i,FullTotals(1))).ToArray();
    var fixture=JsonSerializer.SerializeToElement(new[]{"priceChanged","unitNotDefined","offsetting","doubled"}.ToDictionary(k=>k,k=>FullTotals(size)));
    foreach(var chart in new[]{true,false}){
        var name=$"Rev11_{(chart?"Chart":"Indicators")}_{(ar?"AR":"EN")}_{size}";
        var pdf=Document.Create(root=>root.Page(page=>{
            page.Size(PageSizes.A3.Landscape());page.Margin(30);if(ar)page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily("Cairo","DejaVu Sans").FontSize(15).Bold());
            page.Header().Column(h=>headerMethod.Invoke(null,new object[]{h,(byte[])logoMethod.Invoke(null,new object[]{true})!,ar?"التقرير الإجمالي لنتائج الجرد السنوي 2026":"Consolidated inventory report 2026",ar?"جميع الفروع":"All branches",true}));
            page.Footer().Element(f=>footerMethod.Invoke(null,new object[]{f,ar}));
            page.Content().Column(c=>{
                if(chart){c.Item().Text("QA");differenceCharts.Invoke(null,new object[]{c,chartTotals,chartLocations,false,ar});}
                else consolidatedIndicators.Invoke(null,new object[]{c,fixture,ar});
            });
        })).GeneratePdf();
        var countPages=Regex.Matches(Encoding.Latin1.GetString(pdf),@"/Type\s*/Page\b").Count;
        Check(countPages==(chart?2:1),name+": unexpected extra page ("+countPages+")");
        File.WriteAllBytes(Path.Combine(output,name+".pdf"),pdf);
        Console.WriteLine(name+": PASS");
    }
}

// Shared table layout: verify word boundaries, atomic values and real pagination
// using synthetic data only; no inventory database is opened.
{
    var tableLayout = typeof(DashboardExportService).Assembly.GetType(
        "InventorySystem.Infrastructure.Reports.PdfTableLayout")!;
    var compose = tableLayout.GetMethod("Compose", BindingFlags.NonPublic | BindingFlags.Static)!;
    var allocate = tableLayout.GetMethod("Allocate", BindingFlags.NonPublic | BindingFlags.Static)!;

    string[] Lines(string value, float width, bool atomic)
    {
        var block = compose.Invoke(null, new object[] { value, width, 15f, atomic })!;
        return (string[])block.GetType().GetProperty("Lines")!.GetValue(block)!;
    }

    foreach (var value in new[] { "16-12-2026", "-1,234,567,890.12", "21121257", "C24W-00535" })
        Check(Lines(value, 30f, true).SequenceEqual(new[] { value }), "Atomic value was split: " + value);

    foreach (var value in new[] { "المستودع الرئيسي للبضائع الشتوية", "Long warehouse reference name" })
    {
        var lines = Lines(value, 70f, false);
        Check(lines.Length > 1, "Word wrapping was not exercised");
        Check(string.Join(" ", lines) == value, "Word boundary or content changed");
        Check(lines.SelectMany(line => line.Split(' ')).SequenceEqual(value.Split(' ')),
            "A word was split or lost");
    }

    var labels = new[] { "Date", "Value", "Items" };
    var samples = new[] { new[] { "16-12-2026", "-1,234,567,890.12", "12345" } };
    var widths = (float[])allocate.Invoke(null, new object[]
    {
        300f, new[] { 1f, 1f, 1f }, labels, samples, 15f
    })!;
    Check(Math.Abs(widths.Sum() - 300f) < .01f && widths.All(width => width > 0),
        "Column widths exceed the available page");
    Check(widths[1] > widths[2], "Long financial values must receive additional width");

    foreach (var ar in new[] { true, false })
    {
        var headers = ar
            ? new[] { "رقم الصنف", "اسم المستودع", "تاريخ الجرد", "عدد الأصناف", "فرق القيمة المالية" }
            : new[] { "Item code", "Warehouse name", "Inventory date", "Item count", "Net financial variance" };
        var rows = Enumerable.Range(1, 40).Select(index => new object?[]
        {
            $"2112{index:D5}",
            (ar ? "مستودع المعرض الرئيسي للبضائع الشتوية والصيفية " : "Main warehouse winter and summer merchandise ") + index,
            "16-12-2026",
            123456m + index,
            -1234567890.12m - index
        }).ToArray();

        var pdf = Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A3.Landscape());
            page.Margin(30);
            if (ar) page.ContentFromRightToLeft();
            page.DefaultTextStyle(style => style.FontFamily("Cairo", "DejaVu Sans").FontSize(15).Bold());
            page.Header().Height(330);
            page.Footer().Height(60);
            page.Content().Column(column => tableRender.Invoke(null, new object?[]
            {
                column, ar ? "اختبار الجداول" : "Table layout stress test",
                headers, rows, ar, null, false, false, null, null
            }));
        })).GeneratePdf();

        var pageCount = Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page\b").Count;
        Check(pageCount >= 2, "Long table did not exercise pagination");
        var name = $"PdfTableLayout_Stress_{(ar ? "AR" : "EN")}.pdf";
        File.WriteAllBytes(Path.Combine(output, name), pdf);
        Console.WriteLine($"{name}: PASS ({pageCount} pages)");
    }

    Console.WriteLine("Shared PDF table layout: word boundaries, atomic values and width allocation PASS");
}

// Readability regression: actual individual dashboard renderer (including its
// status, indicators, long names and detailed item tables). Synthetic data only.
{
    var renderer = typeof(DashboardExportService).GetMethod(
        "RenderIndividualPdf", BindingFlags.NonPublic | BindingFlags.Static)!;
    var detailType = typeof(DashboardExportService).GetNestedType("Detail", BindingFlags.NonPublic)!;
    var detailConstructor = detailType.GetConstructors(
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
        .Single(ctor => ctor.GetParameters().Length == 10);

    foreach (var ar in new[] { true, false })
    {
        var details = (System.Collections.IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(detailType))!;
        for (var i = 1; i <= 80; i++)
        {
            details.Add(detailConstructor.Invoke(new object?[]
            {
                $"2112{i:D5}",
                ar ? "صنف تجريبي طويل الاسم مع تفاصيل إضافية" : "Long inventory item name with additional description",
                "TEST-CODE-2026", 5m, i % 2 == 0 ? 10m : 0m,
                5000m, i % 2 == 0 ? 17000m : 0m, 1000m, 1700m, i % 3 == 0
            }));
        }

        var fixtureCategories = new[] { "match", "increase", "decrease", "newlyCounted",
            "fullyDepleted", "priceChanged", "unitNotDefined", "offsetting", "doubled" }
            .ToDictionary(key => key, key => FullTotals(1));

        var dashboard = new InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard.GetInventoryDashboardResponse
        {
            Session = new() { InventoryDate = new DateTime(2026, 12, 16), InventoryType = "Annual", DataState = "BothPresent" },
            Summary = new() { TotalItems = 80, Increase = 40, FullyDepleted = 40, PriceChanged = 80 },
            InventoryQuantity = new() { TotalQuantityBefore = 400m, TotalQuantityAfter = 400m, QuantityIncrease = 200m, QuantityDecrease = 200m },
            Financial = new() { TotalValueBefore = 400000m, TotalValueAfter = 680000m, TotalDifference = 280000m },
            Attention = new() { Total = 80, FullyDepleted = 40, Doubled = 40, PriceChanged = 80 },
            CategoryTotals = fixtureCategories,
            Statuses = new[] {
                new InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard.StatusSummary { Status = "Increase", Count = 40 },
                new InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard.StatusSummary { Status = "FullyDepleted", Count = 40 }
            },
            TopValueDifferences = new[] {
                new InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard.ValueDifferenceItem
                { ItemCode = "21121257", ItemName = ar ? "صنف تجريبي" : "Test item", ValueDifference = 12000m }
            }
        };

        var pairs = new List<InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches.PotentialMatchPair>();
        var pdf = (byte[])renderer.Invoke(null, new object[] {
            dashboard, ar, (ar ? "فرع الجمعية" : "Test branch", ar ? "مستودع المعرض" : "Showroom"), pairs, details
        })!;
        var name = $"IndividualDashboard_Readability_{(ar ? "AR" : "EN")}.pdf";
        Check(Encoding.ASCII.GetString(pdf, 0, 5) == "%PDF-", "Individual dashboard PDF failed");
        File.WriteAllBytes(Path.Combine(output, name), pdf);
        Console.WriteLine(name + ": PASS");
    }
}

// More than three notices must not be replaced by a reference to another report.
foreach (var ar in new[] { true, false })
foreach (var noteCount in new[] { 5, 30 })
{
    var locations = Enumerable.Range(0, 14).Select(i => (
        Label: ar ? "فرع " + arabicNames[i] : "Branch " + (i + 1),
        Totals: Totals(12345678.91m * (i + 1), 23456789.12m * (i + 1)))).ToArray();
    var totals = Totals(locations.Sum(x => x.Totals.GetProperty("valueIncrease").GetDecimal()),
        locations.Sum(x => x.Totals.GetProperty("valueDecrease").GetDecimal()));
    var notes = Enumerable.Range(1, noteCount).Select(i => ar
        ? $"فرع {arabicNames[(i - 1) % 14]} — مستودع {i}: توجد أصناف قبل الجرد، ولا توجد أصناف بعده."
        : $"Branch {(i - 1) % 14 + 1} — Warehouse {i}: items are present before inventory, but no items after inventory.").ToArray();
    var bytes = (byte[])render.Invoke(null, new object[] { ar, 2026, ar ? "سنوي" : "Annual", "16-12-2026",
        (ar ? "جميع الفروع" : "All branches", ar ? "جميع المستودعات" : "All warehouses"),
        14, noteCount, totals, categories, locations, notes })!;
    var name = $"Executive_AllNotes_{(ar ? "AR" : "EN")}_{noteCount}.pdf";
    CheckExecutiveA4(bytes, name);
    Check(Regex.Matches(Encoding.Latin1.GetString(bytes), @"/Type\s*/Page\b").Count >= 2, "Executive pages missing");
    File.WriteAllBytes(Path.Combine(output, name), bytes);
    Console.WriteLine(name + ": PASS");
}
