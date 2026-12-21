using System.Globalization;
using System.Text;
using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService
{
    private sealed record ExecutiveSlice(string Name,decimal Value,bool Increase,double Start,double Fraction,string Color);
    private sealed record ExecutiveCallout(ExecutiveSlice Slice,bool Right,double Y,double Height);

    // Executive PDF only. Keep proportional sectors and allocate leaders to semantic sides.
    // In the routing annulus, interpolate angles in sector order; leaders cannot cross each
    // other there. Beyond the routing circle every leader runs horizontally to its own value.
    private static void ExecutiveVarianceDonut(IContainer container,JsonElement totals,(string Label,JsonElement Totals)[] locations,bool ar,float availableWidth,string title,string netLabel,string unit){
        decimal Read(JsonElement t,string key)=>t.GetProperty(key).GetDecimal();
        string F(double x)=>x.ToString("0.####",CultureInfo.InvariantCulture);
        // Wider canvas and label bands use the previously empty side space.
        float width=availableWidth,height=326,labelWidth=width*.36f;
        double cx=width/2d,cy=height/2d,outer=78,inner=56,thickness=22,edge=outer+thickness/2,route=Math.Min(98,width*.135);
        const double tau=2*Math.PI;
        const string increaseBorder="#B18424",decreaseBorder="#4776B2";
        var greens=new[]{"#38764C","#69A778","#245D3D","#8BBA8B","#4B8C57","#A4CBA3","#326A49"};
        var reds=new[]{"#AB3D45","#D47778","#842E37","#DC9994","#BC565A","#E6AEAA","#92333C"};
        var up=Math.Abs(Read(totals,"valueIncrease"));var down=Math.Abs(Read(totals,"valueDecrease"));var sum=up+down;
        var fractionUp=sum>0?(double)(up/sum):0d;
        // Rotate both rings together so that the increase sector is centered on the right.
        // The arc lengths remain proportional, even when one direction exceeds 50 percent.
        var rotation=0.25-fractionUp/2;
        var source=locations.Length==0 && sum>0?new[]{(Label:ar?"الإجمالي":"Total",Totals:totals)}:locations;
        // Both columns use exactly the same location order. Build the loss ring in
        // reverse clockwise order so its top-to-bottom leaders match the gain column.
        var gains=new ExecutiveSlice[source.Length];
        var losses=new ExecutiveSlice[source.Length];
        void Direction(bool increase,string key,string[] palette,double start,ExecutiveSlice[] output){
            var offset=start;
            for(var step=0;step<source.Length;step++){
                var i=increase?step:source.Length-1-step;
                var location=source[i];
                var amount=Math.Abs(Read(location.Totals,key));
                var f=sum>0?(double)(amount/sum):0d;
                output[i]=new ExecutiveSlice(location.Label,amount,increase,offset,f,palette[i%palette.Length]);
                offset+=f;
            }
        }
        Direction(true,"valueIncrease",greens,0,gains);
        Direction(false,"valueDecrease",reds,fractionUp,losses);
        var slices=gains.Concat(losses).Where(x=>x.Value>0).ToArray();
        var labels=new List<ExecutiveCallout>();
        var pitch=Math.Min(38d,284d/Math.Max(1,source.Length));
        var h=Math.Max(4d,Math.Min(35d,pitch-1.2d));
        for(var i=0;i<source.Length;i++){
            var y=cy+(i-(source.Length-1)/2d)*pitch;
            labels.Add(new ExecutiveCallout(gains[i],true,y,h));
            labels.Add(new ExecutiveCallout(losses[i],false,y,h));
        }
        double Angle(double start)=>tau*(start+rotation)-Math.PI/2;
        var svg=new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {F(width)} {F(height)}'>");
        void Ring(double radius,double stroke,double start,double fraction,string color){
            if(fraction<=0)return;
            var full=tau*radius;
            if(fraction>=0.999999999d)svg.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radius)}' fill='none' stroke='{color}' stroke-width='{F(stroke)}'/>");
            else svg.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radius)}' fill='none' stroke='{color}' stroke-width='{F(stroke)}' stroke-dasharray='{F(full*fraction)} {F(full)}' transform='rotate({F((start+rotation)*360-90)} {F(cx)} {F(cy)})'/>");
        }
        void Separator(double a,double r1,double r2,string color){
            svg.Append($"<path d='M {F(cx+r1*Math.Cos(a))} {F(cy+r1*Math.Sin(a))} L {F(cx+r2*Math.Cos(a))} {F(cy+r2*Math.Sin(a))}' stroke='{color}' stroke-width='2.4'/>");
        }
        Ring(inner,thickness,0,1,"#E4EAE1");Ring(outer,thickness,0,1,"#E4EAE1");
        if(sum>0){
            Ring(inner,thickness,0,fractionUp,"#38764C");Ring(inner,thickness,fractionUp,1-fractionUp,"#AB3D45");
            foreach(var slice in slices)Ring(outer,thickness,slice.Start,slice.Fraction,slice.Color);
            var middle=(inner+outer)/2;
            foreach(var r in new[]{inner-thickness/2,middle,edge}){
                Ring(r,2.2,0,fractionUp,increaseBorder);Ring(r,2.2,fractionUp,1-fractionUp,decreaseBorder);
            }
            if(up>0 && down>0){
                Separator(Angle(0),inner-thickness/2,middle,increaseBorder);
                Separator(Angle(fractionUp),inner-thickness/2,middle,decreaseBorder);
            }
            foreach(var slice in slices)Separator(Angle(slice.Start),middle,edge,slice.Increase?increaseBorder:decreaseBorder);
        }
        foreach(var label in labels.Where(l=>l.Slice.Value>0)){
            var a=Angle(label.Slice.Start+label.Slice.Fraction/2);
            var y=label.Y;
            // Unwrapped target angles follow the same clockwise order as the sectors.
            var phi=Math.Asin(Math.Clamp((y-cy)/route,-1d,1d));
            var b=label.Right?phi:Math.PI-phi;
            var target=label.Right?width-labelWidth:labelWidth;
            var color=label.Right?"#38764C":"#AB3D45";
            var x0=cx+edge*Math.Cos(a);var y0=cy+edge*Math.Sin(a);
            var points=new StringBuilder();
            // Fine sampling keeps the SVG leader close to the non-intersecting polar curve.
            for(var step=0;step<=32;step++){
                var t=step/32d;var r=edge+(route-edge)*t;var angle=a+(b-a)*t;
                points.Append($"{F(cx+r*Math.Cos(angle))},{F(cy+r*Math.Sin(angle))} ");
            }
            points.Append($"{F(target)},{F(y)}");
            svg.Append($"<polyline points='{points}' fill='none' stroke='{color}' stroke-width='1.1' stroke-linejoin='round'/><circle cx='{F(x0)}' cy='{F(y0)}' r='1.2' fill='{color}'/><circle cx='{F(target)}' cy='{F(y)}' r='1.5' fill='{color}'/>");
        }
        // Full-width, uniform callout bands, not separate floating name/value labels.
        // Zero entries retain their matched row but have no misleading sector leader.
        foreach(var label in labels){
            var x=label.Right?width-labelWidth:0;
            var fill=label.Right?"#D4EDDE":"#F3D7D8";
            svg.Append($"<rect x='{F(x)}' y='{F(label.Y-label.Height/2)}' width='{F(labelWidth)}' height='{F(label.Height)}' rx='2.5' fill='{fill}'/>");
        }
        svg.Append("</svg>");
        container.Border(ExecutiveSectionBorderWidth).BorderColor(ExecutiveSectionBorder).Padding(5).Column(panel=>{
            panel.Item().Height(36).ScaleToFit().AlignCenter().Text(title).FontSize(20).Bold();
            panel.Item().AlignCenter().Width(width).Height(height).ContentFromLeftToRight().Layers(layers=>{
                layers.PrimaryLayer().Svg(svg.ToString());
                layers.Layer().AlignCenter().AlignMiddle().Width(82).Column(center=>{
                    center.Item().AlignCenter().Text(netLabel).FontSize(12).Bold();
                    center.Item().Height(22).ScaleToFit().AlignCenter().Text(SignedAmount(up-down)).FontSize(19).Bold().FontColor(Colors.Black);
                    center.Item().AlignCenter().Text(unit).FontSize(12).Bold();
                });
                void Heading(bool onRight,string text,string color){
                    layers.Layer().AlignLeft().AlignTop().PaddingLeft(onRight?width-labelWidth+1:1).Width(labelWidth-2).Height(17).ScaleToFit().AlignCenter().AlignMiddle().Text(text).FontSize(16).Bold().FontColor(Colors.Black);
                }
                Heading(true,ar?"الزيادة":"Increase","#38764C");
                Heading(false,ar?"النقص":"Decrease","#AB3D45");
                foreach(var label in labels){
                    var slice=label.Slice;var x=label.Right?width-labelWidth:0;var bandHeight=(float)label.Height;
                    var amount=DirectionalAmount(slice.Value,slice.Increase?1:-1);
                    var percent = sum > 0 ? P(100m * slice.Value / sum) : "";
                    // Give branch names a larger independent slot, without placing
                    // amounts or percentages on another line.
                    const float inset=2, gap=2;
                    var nameWidth=labelWidth*.40f;
                    var valueWidth=labelWidth*.42f - 10f;
                    var percentWidth=labelWidth-2*inset-2*gap-nameWidth-valueWidth;
                    var textHeight=bandHeight-1.2f;
                    var nameHeight=Math.Min(textHeight,27f);
                    var numberHeight=Math.Min(textHeight,27f);
                    var nameFont=source.Length<=8?16f:14f;
                    var amountFont=source.Length<=8?17f:15f;
                    var percentFont=source.Length<=8?15f:13f;
                    IContainer TextBox(float left,float w,float h)=>layers.Layer().AlignLeft().AlignTop()
                        .PaddingLeft(left).PaddingTop((float)label.Y-h/2).Width(w).Height(h)
                        .ScaleToFit().AlignCenter().AlignMiddle();
                    var nameX=x+inset+(label.Right?valueWidth+percentWidth+2*gap:0);
                    var valueX=x+inset+(label.Right?0:nameWidth+gap);
                    var percentX=valueX+valueWidth+gap;
                    var name=TextBox(nameX,nameWidth,nameHeight);
                    if(ar)name=name.ContentFromRightToLeft();
                    name.Text(slice.Name).FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(nameFont).Bold().FontColor(Colors.Black);
                    void ValueLine(string text, float left, float w, float font)
                    {
                        if (string.IsNullOrEmpty(text))
                            return;

                        // Fit the complete numeric label in its own single-line slot.
                        var isPercent = text.EndsWith("%", StringComparison.Ordinal);
                        var units = text.Sum(ch => char.IsDigit(ch) ? .62f : ch == '%' ? 1f : .36f);
                        font = Math.Min(font, (w - 2f) / units);
                        var lineHeight = Math.Min(numberHeight, font * 1.5f);
                        if (isPercent)
                            text = text.Replace("%", "\u2060%");

                        TextBox(left, w, lineHeight)
                            .ContentFromLeftToRight().AlignCenter().AlignMiddle().Text(text)
                            .FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(font).Bold().FontColor(Colors.Black);
                    }
                    ValueLine(amount,valueX,valueWidth,amountFont);
                    ValueLine(percent,percentX,percentWidth,percentFont);
                }
            });
        });
    }
}
