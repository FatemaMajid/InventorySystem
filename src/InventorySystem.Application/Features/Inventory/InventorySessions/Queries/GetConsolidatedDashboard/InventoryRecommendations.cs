using System.Globalization;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;

public sealed record InventoryRecommendation(string Code, string Priority, string EvidenceAr, string EvidenceEn, string ActionAr, string ActionEn);
public sealed record InventoryRecommendationMetrics(int Count, int Matched, decimal BeforeValue, decimal NetValue, decimal IncreaseValue, decimal DecreaseValue, decimal IncreaseQuantity, decimal DecreaseQuantity, int PriceChanged, int Doubled, int Offsetting, int UnitNotDefined, int NewlyCounted, int FullyDepleted, int MissingValues, int EmptySessions);

// Initial audit policy. Thresholds are relative to the selected scope, not a judgement of loss or fault.
public static class InventoryRecommendations {
    public const decimal HighGrossPercent = 5m;
    public const decimal MediumGrossPercent = 1m;
    public const decimal HighIndicatorPercent = 10m;
    public const decimal LowMatchingPercent = 80m;
    public static InventoryRecommendation[] Evaluate(InventoryRecommendationMetrics m) {
        var list = new List<InventoryRecommendation>();
        string N(decimal v) => v.ToString("#,0.###", CultureInfo.InvariantCulture);
        string Signed(decimal v) => v>0?"+"+N(v):N(v);
        string P(decimal v) => v.ToString("#,0.##", CultureInfo.InvariantCulture);
        string Rate(int n) => m.Count > 0 ? P(100m*n/m.Count)+"%" : "—";
        string Priority(int n) => m.Count > 0 && 100m*n/m.Count >= HighIndicatorPercent ? "high" : "medium";
        void Add(string code,string priority,string ar,string en,string actionAr,string actionEn) => list.Add(new(code,priority,ar,en,actionAr,actionEn));
        if(m.EmptySessions>0) Add("incomplete","high",$"جلسات ببيانات فارغة كلياً أو جزئياً: {N(m.EmptySessions)}",$"Sessions with one or both datasets empty: {N(m.EmptySessions)}","طابق ملفات قبل وبعد الجرد مع المستودعات المحتسبة. إذا كان أحد الملفين فارغاً، وثّق سبب الفراغ وتحقق من الرصيد الفعلي قبل اعتماد النتيجة.","Check pre-count and post-count files against the included warehouses. Document the reason for any empty file and verify actual balances before approval.");
        if(m.MissingValues>0) Add("missingValues","high",$"سجلات أصناف بقيم مالية غير مكتملة: {N(m.MissingValues)}",$"Item records with missing financial values: {N(m.MissingValues)}","استخرج سجلات الأصناف الناقصة مالياً، وطابق أسعارها وكمياتها مع المصدر المعتمد. أعد احتساب الفروقات بعد استكمال البيانات.","Extract incomplete item records and reconcile prices and quantities with the approved source. Recalculate variances after completion.");
        var gross=m.IncreaseValue+m.DecreaseValue;
        if(gross>0){
            decimal? pct=m.BeforeValue>0?100m*gross/m.BeforeValue:null;
            var p=pct is null?"medium":pct.Value>=HighGrossPercent?"high":pct.Value>=MediumGrossPercent?"medium":"low";
            Add("financial",p,$"إجمالي الفروقات المطلقة: {N(gross)} د.ع؛ صافي الفرق: {Signed(m.NetValue)} د.ع"+(pct.HasValue?$"؛ نسبة المطلقة إلى قيمة قبل الجرد: {P(pct.Value)}%":"؛ النسبة غير متاحة"),$"Gross absolute variance: {N(gross)} IQD; net: {Signed(m.NetValue)} IQD"+(pct.HasValue?$"; gross / before value: {P(pct.Value)}%":"; ratio unavailable"),"رتّب الأصناف حسب القيمة المطلقة للفرق المالي. ابدأ بالأعلى تأثيراً، وطابق الكمية والسعر قبل وبعد الجرد مع السجلات. وثّق الفروقات المبررة والمتبقية قبل أي تسوية.","Rank items by absolute financial variance. Start with the highest-impact items and reconcile quantities and prices before and after the count. Document explained and outstanding variances before any adjustment.");
        }
        if(m.Count>0 && 100m*m.Matched/m.Count<LowMatchingPercent) Add("matching",100m*m.Matched/m.Count<50m?"high":"medium",$"نسبة تطابق الكميات: {Rate(m.Matched)} ({N(m.Matched)} من {N(m.Count)})",$"Quantity matching rate: {Rate(m.Matched)} ({N(m.Matched)} of {N(m.Count)})","ابدأ بالأصناف غير المتطابقة ذات الأثر المالي الأعلى. نفّذ عينة إعادة عد مستقلة، وقارنها مع الأرصدة المسجلة ثم حدّد الأصناف التي تحتاج إعادة عد أوسع.","Start with mismatched items having the largest financial impact. Independently recount a sample, compare against recorded balances, and identify items requiring broader recounts.");
        if(m.DecreaseQuantity>0) Add("quantityDecrease","medium",$"مجموع النقص بالكميات: {Signed(-Math.Abs(m.DecreaseQuantity))}",$"Total quantity decreases: {Signed(-Math.Abs(m.DecreaseQuantity))}","استخرج الأصناف ذات النقص وراجع حركات الصرف والتحويل والمرتجعات قرب تاريخ الجرد. أعد عد الأصناف غير المبررة وتحقق من مستندات الحركة قبل التسوية.","Extract shortage items and review issues, transfers and returns near the count date. Recount unexplained items and verify movement documents before adjustment.");
        if(m.IncreaseQuantity>0) Add("quantityIncrease","medium",$"مجموع الزيادة بالكميات: {Signed(Math.Abs(m.IncreaseQuantity))}",$"Total quantity increases: {Signed(Math.Abs(m.IncreaseQuantity))}","استخرج الأصناف ذات الزيادة وقارن حركات الاستلام والتحويل مع تاريخ تسجيلها. تحقق من تكرار العد أو التسجيل، ولا تعتمد الزيادة كتسوية قبل توثيق السبب.","Extract surplus items and compare receipts and transfers with posting dates. Check duplicate counting or posting; document the reason before approving an adjustment.");
        void Indicator(string code,int n,string ar,string en,string actionAr,string actionEn){if(n>0)Add(code,Priority(n),$"{ar}: {N(n)} ({Rate(n)})",$"{en}: {N(n)} ({Rate(n)})",actionAr,actionEn);}
        Indicator("price",m.PriceChanged,"أصناف تغير سعر المستهلك","Consumer price changes","استخرج الأصناف التي تغير سعرها بمقدار 500 د.ع فأكثر، وافصل الزيادة عن النقص. طابق السعر وتاريخ سريانه مع قوائم الأسعار المعتمدة، وراجع التغييرات غير الموثقة.","Extract price changes of at least 500 IQD and separate increases from decreases. Verify price and effective date against approved price lists; investigate undocumented changes.");
        Indicator("doubled",m.Doubled,"الأصناف المضاعفة","Doubled items","راجع الأصناف المضاعفة حسب المستودع. قارن الكمية مع ملفات العد الأصلية وتحقق من تكرار السجل أو العد، ثم أعد العد عند عدم وجود مبرر.","Review doubled items by warehouse against original count files. Check duplicate records or counting and recount unexplained cases.");
        Indicator("offsetting",m.Offsetting,"الأصناف المتقابلة المحتملة","Potential offsetting items","طابق الأزواج المقترحة باستخدام رمز الصنف والباركود والاسم والوحدة. تحقق من وجود خطأ في تسجيل الصنف، ولا تعتمد المقابلة كتسوية تلقائية.","Verify proposed pairs using item code, barcode, name and unit. Investigate item registration errors; do not approve an automatic offset.");
        Indicator("units",m.UnitNotDefined,"الوحدات غير المعرفة","Undefined units","استخرج قائمة الأصناف بلا وحدة معرفة، وطابق الوحدة مع بطاقة الصنف. راجع معاملات التحويل بين الوحدات قبل تعديل البيانات الأساسية.","List items without a defined unit and verify against item master records. Review conversion factors before editing master data.");
        Indicator("new",m.NewlyCounted,"الأصناف الجديدة بعد الجرد","Newly counted items","طابق الأصناف الجديدة مع مستندات الاستلام والتحويل وتواريخ تسجيلها. تحقق من الرصيد الافتتاحي ورمز الصنف قبل اعتماد الإضافة.","Match newly counted items to receipt and transfer documents and posting dates. Verify opening balances and item codes before approving additions.");
        Indicator("depleted",m.FullyDepleted,"الأصناف ذات رصيد صفر بعد الجرد","Items with zero balance after count","راجع الأصناف ذات الرصيد الصفري بدءاً بالأعلى قيمة قبل الجرد. تحقق من النفاد الفعلي بمراجعة الصرف والتحويل وإعادة العد عند عدم وجود مبرر.","Start with zero-balance items having the highest pre-count value. Verify actual depletion through issues and transfers, and recount unexplained cases.");
        return list.OrderBy(x=>x.Priority=="high"?0:x.Priority=="medium"?1:2).ToArray();
    }
}
