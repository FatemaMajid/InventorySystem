using System.Globalization;
using System.Text.Json;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;

public sealed record AnalysisSection(string Key,string Title,string[] Paragraphs,string[] Headers,string[][] Rows);
public sealed record AnalysisDocument(string Title,string Scope,string[] Decisions,AnalysisSection[] Sections,string Note) {
    public string? PeriodStart { get; init; }
    public string? PeriodEnd { get; init; }
    public int BranchCount { get; init; }
    public int SessionCount { get; init; }
}
public sealed record AnalysisDocuments(AnalysisDocument Ar,AnalysisDocument En);

// One read-only report model for the API and PDF. Ratios are undefined for a nonpositive base.
public static class InventoryAnalysisReport {
    public static JsonElement Json(object value)=>JsonSerializer.SerializeToElement(value,new JsonSerializerOptions(JsonSerializerDefaults.Web));
    public static AnalysisDocuments BuildBoth(JsonElement data)=>new(Build(data,true),Build(data,false));
    static JsonElement G(JsonElement x,string k)=>x.ValueKind==JsonValueKind.Object&&x.TryGetProperty(k,out var v)?v:default;
    static JsonElement[] A(JsonElement x,string k)=>G(x,k).ValueKind==JsonValueKind.Array?G(x,k).EnumerateArray().ToArray():[];
    static decimal? V(JsonElement x,string k)=>G(x,k).ValueKind==JsonValueKind.Number&&G(x,k).TryGetDecimal(out var v)?v:null;
    static string T(JsonElement x,string k)=>G(x,k).ValueKind==JsonValueKind.String?G(x,k).GetString()??"":"";
    public static decimal? Ratio(decimal? n,decimal? d)=>n.HasValue&&d>0?100m*n.Value/d.Value:null;
    static decimal? Gross(JsonElement t)=>V(t,"valueIncrease")+V(t,"valueDecrease");
    static string N(decimal? x)=>x?.ToString("#,0.##",CultureInfo.InvariantCulture)??"—";
    static string S(decimal? x)=>x>0?"+"+N(x):N(x);
    static string P(decimal? x)=>x.HasValue?N(x)+"%":"—";
    static JsonElement Tot(JsonElement x)=>G(x,"totals");
    public static string Priority(decimal? grossRate,decimal? netRate,decimal? matching,bool incomplete,bool missing){
        if(incomplete||missing||grossRate>=25m||Math.Abs(netRate??0)>=10m)return "urgent";
        if(grossRate>=10m||Math.Abs(netRate??0)>=5m||matching<50m)return "high";
        if(!grossRate.HasValue||!matching.HasValue||grossRate>=5m||Math.Abs(netRate??0)>=1m||matching<80m)return "medium";
        return "routine";
    }
    public static AnalysisDocument Build(JsonElement data,bool ar){
        string L(string a,string e)=>ar?a:e;
        string Name(JsonElement x,string k)=>new[]{T(x,k+(ar?"":"English")),T(x,k),T(x,k+"English")}.FirstOrDefault(s=>!string.IsNullOrWhiteSpace(s))??"—";
        string Type(JsonElement x)=>T(x,"inventoryType") switch{"Annual"=>L("سنوي","Annual"),"SemiAnnual"=>L("نصف سنوي","Semiannual"),_=>""};
        string Location(JsonElement x)=>(Name(x,"storeName").Contains(Name(x,"branchName").Replace(ar?"فرع ":"Branch ",""),StringComparison.OrdinalIgnoreCase)?Name(x,"storeName"):Name(x,"branchName")+" / "+Name(x,"storeName"))+(G(data,"combinedTypes").ValueKind==JsonValueKind.True&&Type(x)!=""?" — "+Type(x):"");
        string Level(string p)=>p switch{"urgent"=>L("عاجلة","Urgent"),"high"=>L("عالية","High"),"medium"=>L("متوسطة","Medium"),_=>L("متابعة دورية","Routine review")};
        bool Has(JsonElement x,string code)=>A(x,"recommendations").Any(y=>T(y,"code")==code);
        string PriorityOf(JsonElement x){var t=Tot(x);return Priority(Ratio(Gross(t),V(t,"valueBefore")),Ratio(V(t,"valueDifference"),V(t,"valueBefore")),Ratio(V(t,"matchedItemCount"),V(t,"count")),Has(x,"incomplete"),Has(x,"missingValues"));}
        var sections=new List<AnalysisSection>();
        void Add(string key,string title,string[]? ps=null,string[]? headers=null,IEnumerable<string[]>? rows=null)=>sections.Add(new(key,title,ps??[],headers??[],rows?.ToArray()??[]));
        var branches=A(data,"branches");var sessions=A(data,"sessions");var totals=Tot(data);var cats=G(data,"categories");
        JsonElement Cat(string k)=>G(cats,k);
        var count=V(totals,"count");var matched=V(Cat("match"),"count")??V(totals,"matchedItemCount");var rate=Ratio(matched,count);var net=V(totals,"valueDifference");var before=V(totals,"valueBefore");var gross=Gross(totals);var gr=Ratio(gross,before);var nr=Ratio(net,before);
        var title=L("تقرير نتائج الجرد والتوصيات","Inventory results and recommendations");
        var dates=sessions.Select(x=>T(x,"inventoryDate")).Where(x=>x.Length>=10).Select(x=>x[..10]).OrderBy(x=>x).ToArray();
        var scope=L("الفروع: ","Branches: ")+N(branches.Length)+L(" | الجلسات: "," | Sessions: ")+N(sessions.Length)+(dates.Length==0?"":" | "+dates[0]+" — "+dates[^1]);
        if(branches.Length==1)scope+=" | "+Name(branches[0],"branchName");
        if(sessions.Length==1)scope+=" | "+Name(sessions[0],"storeName");
        var combined=G(data,"combinedTypes").ValueKind==JsonValueKind.True;
        var note=L("الأسباب احتمالات للتدقيق وليست خسائر مثبتة. المؤشرات قد تتداخل. الأولويات والمدد والأهداف خاضعة لاعتماد الإدارة.","Potential causes are audit hypotheses, not proven losses. Indicators may overlap. Priorities, timelines and targets require management approval.");
        if(sessions.Length==0)return new(title,scope,[],[new("summary",L("الملخص التنفيذي","Executive summary"),[L("لا توجد جلسات ضمن النطاق المحدد.","No sessions in the selected scope.")],[],[])],note);
        var incomplete=sessions.Where(x=>Has(x,"incomplete")||T(x,"dataState") is "BothEmpty" or "BeforeEmpty" or "AfterEmpty").OrderByDescending(x=>T(x,"dataState")!="BothEmpty").ThenByDescending(x=>V(Tot(x),"valueBefore")??0m).ToArray();
        var decisions=new List<string>();
        if(incomplete.Length>0)decisions.Add(L("التحقق من اكتمال الجرد خلال 3 أيام، بدءاً بـ ","Verify count completeness within 3 days, starting with ")+Location(incomplete[0])+L("؛ وتأكيد حالة المواقع الفارغة.","; confirm the status of empty sites."));
        if(Has(data,"missingValues"))decisions.Add(L("استكمال القيم المالية الناقصة قبل اعتماد نتائج الجرد.","Complete missing financial values before approving the results."));
        if(gr>=5m||rate<80m)decisions.Add(L("تعليق تسوية الفروقات الكبيرة لحين إعادة العد ومطابقة المستندات.","Defer major variance adjustments until recount and document reconciliation."));
        decisions.Add(L("اعتماد خطة المعالجة وأهداف التحسن المقترحة ومراجعتها بجرد لاحق.","Approve the proposed corrective plan and improvement targets; review them at a subsequent count."));
        var summary=new List<string>{L("عدد سجلات الأصناف غير المتطابقة كمياً: ","Quantity-unmatched records: ")+N(count-matched)+" ("+P(Ratio(count-matched,count))+"). "+L("التطابق: ","Matching: ")+P(rate)+L(" من "," of ")+N(count)+L(" سجل صنف."," item records.")};
        if(combined)summary.Add(L("النتائج مجموع سجلات الجرد السنوي والنصف سنوي وليست رصيداً فعلياً في تاريخ واحد؛ قد يتكرر الصنف والموقع بين النوعين.","Results combine annual and semiannual count records, not stock at one date; items and locations can recur across types."));
        if(sessions.Any(x=>T(x,"status")!=""&&T(x,"status")!="Completed"))summary.Add(L("الجلسة غير مكتملة؛ النتائج أولية ولا تعتمد للتسوية.","Count session is not completed; results are provisional and not for adjustment approval."));
        if(Has(data,"missingValues"))summary.Add(L("القيم المالية والنسب أولية بسبب وجود بيانات مالية ناقصة.","Financial values and ratios are provisional because financial records are incomplete."));
        if(count==0)summary.Add(L("لا توجد سجلات أصناف؛ لا يمكن قياس الدقة.","No item records; accuracy cannot be measured."));
        Add("summary",L("أولاً: الملخص التنفيذي ونتائج الجرد","1. Executive summary and results"),summary.ToArray(),[L("المؤشر","Metric"),L("قبل الجرد","Before"),L("بعد الجرد","After"),L("صافي الفرق","Net variance")],new[]{new[]{L("الكميات","Quantity"),N(V(totals,"quantityBefore")),N(V(totals,"quantityAfter")),S(V(totals,"quantityAfter")-V(totals,"quantityBefore"))},new[]{L("القيمة (د.ع)","Value (IQD)"),N(before),N(V(totals,"valueAfter")),S(net)}});
        Add("status",L("حالة الأصناف والفروقات","Item status and variances"),[L("الفروقات المالية المطلقة: ","Gross financial variance: ")+N(gross)+" ("+P(gr)+"). "+L("صافي فرق القيمة: ","Net rate: ")+P(nr)+L(". الصافي وحده لا يعكس حجم الفروقات؛ يجب تدقيق الزيادة والنقص كلٌّ على حدة.",". Net variance alone understates gross discrepancies; review both directions independently."),L("زيادة القيمة: ","Value surplus: ")+S(V(totals,"valueIncrease"))+L("؛ نقص القيمة: ","; value shortage: ")+S(-V(totals,"valueDecrease"))],[L("حالة الأصناف","Status"),L("العدد","Count"),L("النسبة","Rate"),L("فرق القيمة (د.ع)","Value variance (IQD)")],new[]{("match",L("متطابقة كمياً","Quantity matched")),("increase",L("زيادة الكميات","Quantity surplus")),("decrease",L("نقص الكميات","Quantity shortage")),("newlyCounted",L("جديدة بعد الجرد","Newly counted")),("fullyDepleted",L("رصيد صفر بعد الجرد","Zero after count"))}.Select(x=>new[]{x.Item2,N(V(Cat(x.Item1),"count")),P(Ratio(V(Cat(x.Item1),"count"),count)),S(V(Cat(x.Item1),"valueDifference"))}));
        if(combined)Add("types",L("نتائج كل نوع جرد","Results by count type"),null,[L("النوع","Type"),L("الجلسات","Sessions"),L("السجلات","Records"),L("صافي القيمة","Net value")],A(data,"typeTotals").Select(x=>new[]{Type(x),N(V(x,"sessionCount")),N(V(Tot(x),"count")),S(V(Tot(x),"valueDifference"))}));
        var locations=branches.OrderByDescending(x=>Gross(Tot(x))).ToArray();
        var neg=branches.Where(x=>V(Tot(x),"valueDifference")<0).OrderBy(x=>V(Tot(x),"valueDifference")).ToArray();
        var locNotes=new List<string>{L("النسب محسوبة من قيمة المخزون قبل الجرد.","Rates use pre-count inventory value.")};
        if(neg.Length>1){var top=neg.Take(3).ToArray();locNotes.Add(string.Join(" / ",top.Select(x=>Name(x,"branchName")))+L(" تمثل "," account for ")+P(Ratio(top.Sum(x=>-V(Tot(x),"valueDifference")??0m),neg.Sum(x=>-V(Tot(x),"valueDifference")??0m)))+L(" من مجموع صافي نقص الفروع قبل تعويض الزيادات."," of total net shortages at negative-net branches, before offsetting surpluses."));}
        if(branches.Any(x=>V(Tot(x),"valueDifference")>0&&Ratio(Gross(Tot(x)),V(Tot(x),"valueBefore"))>=5))locNotes.Add(L("الزيادة الصافية لا تثبت سلامة الأرصدة عندما تكون الفروقات المطلقة مرتفعة.","A net surplus does not establish stock accuracy when gross variances are high."));
        Add("branches",L("ثانياً: مقارنة نتائج الفروع","2. Branch comparison"),locNotes.ToArray(),[L("الفرع","Branch"),L("صافي الفرق","Net variance"),L("نسبة الصافي","Net rate"),L("الفروقات المطلقة","Gross variance"),L("نسبة المطلقة","Gross rate"),L("الأولوية","Priority")],locations.Select(x=>{var t=Tot(x);return new[]{Name(x,"branchName"),S(V(t,"valueDifference")),P(Ratio(V(t,"valueDifference"),V(t,"valueBefore"))),N(Gross(t)),P(Ratio(Gross(t),V(t,"valueBefore"))),Level(PriorityOf(x))};}));
        // Consolidate findings per session. Keep actions in the corrective plan, not in every evidence row.
        var warehouseFindings=new Dictionary<JsonElement,List<string>>();
        void W(JsonElement x,string obs){if(!warehouseFindings.TryGetValue(x,out var list))warehouseFindings[x]=list=new();if(!list.Contains(obs))list.Add(obs);}
        foreach(var x in incomplete){var t=Tot(x);var state=T(x,"dataState");W(x,state=="AfterEmpty"?L("بيانات قبل الجرد فقط: ","Pre-count records only: ")+N(V(t,"count"))+L(" سجل؛ كمية "," records; quantity ")+N(V(t,"quantityBefore"))+L("؛ قيمة ","; value ")+N(V(t,"valueBefore")):state=="BeforeEmpty"?L("ملف قبل الجرد بلا سجلات.","Pre-count file has no records."):state=="BothEmpty"?L("لا توجد سجلات قبل وبعد الجرد.","No records before or after count."):L("اكتمال بيانات الجرد غير مؤكد.","Count data completeness requires verification."));}
        foreach(var x in sessions.Where(x=>!incomplete.Contains(x)&&V(Tot(x),"quantityBefore")==0&&V(Tot(x),"quantityAfter")==0))W(x,L("مجموع الكميات صفر قبل وبعد؛ قد تتعوض الكميات السالبة والموجبة.","Total quantities zero before and after; positive and negative quantities may offset."));
        foreach(var x in sessions.Where(x=>Has(x,"missingValues")))W(x,L("قيم مالية غير مكتملة.","Incomplete financial values."));
        var worst=sessions.Where(x=>V(Tot(x),"valueDifference")<0).OrderBy(x=>V(Tot(x),"valueDifference")).FirstOrDefault();
        if(worst.ValueKind==JsonValueKind.Object)W(worst,L("أعلى صافي نقص في جلسة مستودع: ","Largest net shortage in a warehouse session: ")+S(V(Tot(worst),"valueDifference")));
        var transferGroups=new List<JsonElement>();
        foreach(var group in sessions.GroupBy(x=>(V(x,"branchId"),T(x,"inventoryType")))){var minus=group.Where(x=>V(Tot(x),"valueDifference")<0).ToArray();var plus=group.Where(x=>V(Tot(x),"valueDifference")>0).ToArray();if(minus.Length>0&&plus.Length>0){transferGroups.AddRange(minus);transferGroups.AddRange(plus);W(minus[0],L("نقص في ","Shortage at ")+string.Join("؛ ",minus.Select(x=>Name(x,"storeName")+" "+S(V(Tot(x),"valueDifference"))))+L(" مقابل زيادة في "," versus surplus at ")+string.Join("؛ ",plus.Select(x=>Name(x,"storeName")+" "+S(V(Tot(x),"valueDifference"))))+L("؛ احتمال عدم مطابقة التحويلات.","; possible transfer mismatch."));}}
        var good=sessions.Where(x=>!incomplete.Contains(x)&&!Has(x,"missingValues")&&V(Tot(x),"count")>0&&Ratio(Gross(Tot(x)),V(Tot(x),"valueBefore")) is <=1m).OrderBy(x=>Ratio(Gross(Tot(x)),V(Tot(x),"valueBefore"))).FirstOrDefault();
        if(good.ValueKind==JsonValueKind.Object)W(good,L("فروقات مطلقة منخفضة: ","Low gross variance: ")+P(Ratio(Gross(Tot(good)),V(Tot(good),"valueBefore")))+L(".","."));
        string WarehouseAction(JsonElement x){
            var actions=new List<string>();var state=T(x,"dataState");
            if(state=="BothEmpty")actions.Add(L("تأكيد خلو المستودع أو استكمال ملفاته وتوثيق الحالة.","Confirm empty stock or complete files and document the result."));
            else if(incomplete.Contains(x))actions.Add(L("استكمال الملفات وإعادة العد ومطابقة التحويلات قبل التسوية.","Complete files, recount and reconcile transfers before adjustment."));
            if(Has(x,"missingValues"))actions.Add(L("استكمال القيم من المستندات المعتمدة.","Complete values from approved records."));
            if(x.Equals(worst))actions.Add(L("إعادة عد الأصناف الأعلى قيمة ومراجعة حركتها.","Recount highest-value items and review movements."));
            if(transferGroups.Contains(x))actions.Add(L("مطابقة التحويلات بين المستودعات بالرمز والمستند.","Match transfers between warehouses by code and document."));
            if(x.Equals(good))actions.Add(L("توثيق إجراءات العد وتعميمها بعد التحقق من دقتها.","Document count procedures and replicate after validation."));
            return actions.Count==0?L("التحقق من الأرصدة وملفات العد.","Verify balances and count files."):string.Join(" ",actions);
        }
        Add("warehouses",L("ثالثاً: أبرز ملاحظات المستودعات","3. Key warehouse findings"),warehouseFindings.Count==0?[L("لا توجد حالات خاصة وفق البيانات المتاحة.","No special findings in available data.")]:null,[L("المستودع","Warehouse"),L("الملاحظة","Finding"),L("الإجراء المطلوب","Required action")],warehouseFindings.OrderBy(x=>T(x.Key,"dataState")=="AfterEmpty"?0:T(x.Key,"dataState")=="BothEmpty"?2:1).ThenByDescending(x=>Gross(Tot(x.Key))).Select(x=>new[]{Location(x.Key),string.Join(" ",x.Value),WarehouseAction(x.Key)}));
        var indicatorRows=new List<string[]>();
        void I(string k,string label,string obs){var n=V(Cat(k),"count");if(n>0)indicatorRows.Add([label,N(n),obs,k switch{
            "fullyDepleted"=>L("إعادة العد ومطابقة الصرف والمبيعات والتحويل والتالف.","Recount and reconcile issues, sales, transfers and damage."),
            "newlyCounted"=>L("مطابقة الأصناف الصفرية ومستندات الاستلام والرموز.","Match zero-stock items, receipt records and codes."),
            "priceChanged"=>L("تدقيق قوائم الأسعار وتواريخ السريان وفصل أثر السعر عن الكمية.","Check approved prices and effective dates; separate price and quantity effects."),
            "doubled"=>L("إعادة عد مستقلة وفحص اللصاقات والقارئات ومنع تكرار القراءة.","Independently recount, test labels and scanners, prevent duplicate reads."),
            "offsetting"=>L("مطابقة الأزواج بالرمز والموديل واللون والقياس وفصل المتشابهات.","Verify pairs by code, model, color and size; segregate similar items."),
            _=>L("تعريف الوحدات وتدقيق معاملات التحويل.","Define units and verify conversion factors.")
        }]);}
        I("fullyDepleted",L("رصيد صفر بعد الجرد","Zero after count"),L("قيمة سابقة ","Previous value ")+N(V(Cat("fullyDepleted"),"valueBefore")));
        I("newlyCounted",L("أصناف جديدة","New items"),L("قيمة بعد الجرد ","After value ")+N(V(Cat("newlyCounted"),"valueAfter")));
        I("priceChanged",L("تغير سعر المستهلك","Consumer price changes"),L("زيادة ","Increase ")+N(V(totals,"increasedPriceItemCount"))+L("؛ نقص ","; decrease ")+N(V(totals,"decreasedPriceItemCount"))+L("؛ صافي فرق المجموعة ","; group net variance ")+S(V(Cat("priceChanged"),"valueDifference"))+L(" (ليس أثر السعر وحده)."," (not price-only impact)."));
        var distribution=A(data,"doubledDistribution");
        var showroom=distribution.Where(x=>T(x,"storeType")=="showroom").Sum(x=>V(x,"count")??0m);
        var main=distribution.Where(x=>T(x,"storeType")=="main").Sum(x=>V(x,"count")??0m);
        I("doubled",L("أصناف مضاعفة","Doubled items"),N(V(Cat("doubled"),"quantityBefore"))+" → "+N(V(Cat("doubled"),"quantityAfter"))+L("؛ فرق القيمة ","; value variance ")+S(V(Cat("doubled"),"valueDifference"))+L("؛ احتمال تكرار العد.","; possible duplicate counting.")+(showroom+main>0?L(" المعارض: "," Showrooms: ")+N(showroom)+L("؛ المخازن: ","; main stores: ")+N(main):""));
        I("offsetting",L("أصناف متقابلة","Offsetting items"),L("الفروقات المطلقة ","Gross variance ")+N(Gross(Cat("offsetting")))+L("؛ احتمال خلط أصناف متشابهة.","; possible similar-item confusion."));
        I("unitNotDefined",L("وحدة أولى غير معرفة","Undefined first unit"),L("نقص في البيانات الأساسية.","Missing master data."));
        Add("indicators",L("رابعاً: مؤشرات لوحة التحكم","4. Audit indicators"),indicatorRows.Count==0?[L("لا توجد حالات إضافية مثبتة ضمن المؤشرات المتاحة.","No additional cases identified in the available indicators.")]:null,[L("المؤشر","Indicator"),L("العدد","Count"),L("الدلالة","Evidence"),L("التوصية","Recommendation")],indicatorRows);
        // Compact schedule: findings carry their local remedies; this table assigns time and ownership.
        bool Any(params string[] codes)=>codes.Any(code=>Has(data,code));
        bool Cases(string key)=>V(Cat(key),"count")>0;
        var plan=new List<string[]>();
        void Action(string time,string task,string owner,string outcome)=>plan.Add([time,task,owner,outcome]);
        if(incomplete.Length>0||Any("missingValues"))Action(L("3 أيام","3 days"),L("استكمال ملفات الجرد والقيم الناقصة وتوثيق المواقع الفارغة.","Complete count files and missing values; document empty sites."),L("التدقيق والفروع والحاسبة","Audit / branches / IT"),L("ملفات مكتملة ومحضر تحقق","Complete files and verification record"));
        if(gr>0||rate<80m||Cases("fullyDepleted")||Cases("newlyCounted")||Cases("doubled")||Cases("offsetting"))Action(L("أسبوع","1 week"),L("إعادة عد الأعلى قيمة والصفرية والجديدة والمضاعفة والمتقابلة؛ توثيق أسباب الفروق قبل التسوية.","Recount high-value, zero, new, doubled and offsetting items; document variances before adjustment."),L("التدقيق ولجان الجرد","Audit / count teams"),L("محضر إعادة عد وكشف فروقات","Recount and variance register"));
        if(Cases("doubled")||Cases("offsetting")||Cases("priceChanged")||Cases("unitNotDefined")||Any("doubled","offsetting","price","units"))Action(L("أسبوعان","2 weeks"),L("فحص اللصاقات والقارئات وتعريف الوحدات ومراجعة الأسعار حسب المؤشرات المتأثرة.","Test labels/scanners, define units and review prices for affected indicators."),L("الحاسبة والفروع والتسعير","IT / branches / pricing"),L("كشف تصحيحات ونتائج الفحص","Correction register and test results"));
        Action(L("1–3 أشهر","1–3 months"),L("تنظيم مواقع التخزين وتوحيد الاستلام والتحويل ومتابعة الفروقات.","Organize locations, standardize receipts/transfers and track variances."),L("المستودعات والحسابات","Warehouses / accounts"),L("إجراءات معتمدة وسجل متابعة","Approved procedures and tracking register"));
        Action(L("مستمر","Ongoing"),L("جرد دوري ومفاجئ وقياس التحسن وإغلاق الحالات الموثقة.","Cycle and surprise counts, measure improvement and close documented cases."),L("الفروع والتدقيق","Branches / audit"),L("تقارير متابعة دورية","Periodic follow-up reports"));
        Add("plan",L("سادساً: خطة المعالجة","6. Corrective action plan"),null,[L("المدة","Duration"),L("الإجراء","Action"),L("الجهة المقترحة","Proposed owner"),L("دليل الإنجاز","Completion evidence")],plan);
        var improve=new List<string>{
            L("التنظيم: ترميز الرفوف والمواقع، وفصل المتشابهات، وتحديد مسؤول لكل منطقة.","Organization: code shelves and locations, segregate similar items and assign area owners."),
            L("الباركود: اختبار اللصاقات والقارئات قبل الجرد واستبدال التالف ومعالجة الرموز المكررة.","Barcode: test labels and scanners before counts, replace damaged labels and resolve duplicate codes."),
            L("الحركات: مطابقة الاستلام والصرف بالمستندات، وتأكيد التحويل من المستلم ومتابعة المعلق يومياً.","Movements: reconcile receipts/issues to documents, require receiver confirmation and review pending transfers daily."),
            L("التالف والمرتجعات: تخصيص مواقع مستقلة وتوثيق الحركات قبل التسوية.","Damage/returns: separate locations and document movements before adjustment."),
            L("الجرد والرقابة: إيقاف الحركة أثناء العد، عد دون إظهار الرصيد الدفتري، وجرد أسبوعي للحساس وشهري للأقسام ذات الأولوية.","Counting: freeze movements, blind counts, weekly sensitive-item and monthly priority-section counts."),
            L("المتابعة: سجل للفروقات والسبب والمسؤول والمستند والحالة، ورفع غير المعالج للإدارة.","Follow-up: variance register with cause, owner, document and status; escalate unresolved cases.")};
        Add("improvements",L("خامساً: تحسين العمل في المستودعات","5. Warehouse operational improvements"),improve.ToArray());
        Add("targets",L("سابعاً: مؤشرات قياس التحسن","7. Improvement targets"),null,[L("المؤشر","Metric"),L("الحالي","Current"),L("هدف أولي","Initial target"),L("هدف لاحق","Later target")],new[]{new[]{L("التطابق الكمي","Quantity matching"),P(rate),L("80% فأكثر","≥ 80%"),L("90% فأكثر","≥ 90%")},new[]{L("الفروقات المطلقة من قيمة المخزون","Gross variance rate"),P(gr),L("أقل من 5%","< 5%"),L("3% فأقل","≤ 3%")},new[]{L("صافي فرق القيمة المطلق","Absolute net variance rate"),P(nr.HasValue?Math.Abs(nr.Value):null),L("أقل من 1%","< 1%"),L("أقل من 1%","< 1%")},new[]{L("الوحدات غير المعرفة","Undefined units"),N(V(Cat("unitNotDefined"),"count")),"0","0"},new[]{L("الأصناف المضاعفة","Doubled items"),N(V(Cat("doubled"),"count")),L("صفر غير مبررة","Zero unexplained"),L("صفر غير مبررة","Zero unexplained")}});
        var order=new[]{"summary","status","types","branches","warehouses","indicators","improvements","plan","targets"};
        return new(title,scope,decisions.ToArray(),sections.OrderBy(x=>Array.IndexOf(order,x.Key)).ToArray(),note) { PeriodStart=dates.FirstOrDefault(), PeriodEnd=dates.LastOrDefault(), BranchCount=branches.Length, SessionCount=sessions.Length };
    }
}
