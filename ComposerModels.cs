using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace LLComposer;

public enum StepMode { WidthSlope = 0, DeltaXY = 1, Daylight = 2 }
public enum StepCondition { Always = 0, FillOnly = 1, CutOnly = 2 }
public enum PointAnnoWhere { None = 0, DataBand = 1, InPlace = 2, Both = 3 }
public enum PointAnnoWhat { ElevOnly = 0, OffsetOnly = 1, OffsetAndElev = 2, CodeAndElev = 3 }
public enum LinkLabelMode { None = 0, CrossSlope = 1, SlopeRatio = 2, Length = 3, HeightDiff = 4 }

public class PartParam { public string Name { get; set; } = "W1"; public string Label { get; set; } = "参数"; public double Value { get; set; } = 3.75; }
public class PartShape { public string Name { get; set; } = "路缘石"; public bool IsRightSide { get; set; } = true; public string PointIds { get; set; } = ""; public string Layer { get; set; } = "HDM_附属构造"; public string HatchPattern { get; set; } = "ANSI31"; public bool ShowAreaOnCad { get; set; } = true; public bool DeductFromEarthwork { get; set; } = true; public PartShape Clone() => (PartShape)MemberwiseClone(); }
public class PartStep
{
    public string Id { get; set; } = "P1";
    public string FromId { get; set; } = "Origin";
    public StepMode Mode { get; set; } = StepMode.WidthSlope;
    public StepCondition Condition { get; set; } = StepCondition.Always;
    public string Arg1 { get; set; } = "W1";
    public string Arg2 { get; set; } = "S1";
    public string BenchW { get; set; } = "1.5";
    public string BenchS { get; set; } = "-2.0";
    // 点标注属性 (Point Code & Label)
    public string PointCode { get; set; } = "ETW";
    public PointAnnoWhere AnnoWhere { get; set; } = PointAnnoWhere.DataBand;
    public PointAnnoWhat AnnoWhat { get; set; } = PointAnnoWhat.OffsetAndElev;
    public string AnnoPrefix { get; set; } = "";
    // 线标注属性 (Link Code & Label)
    public string LinkCode { get; set; } = "Top";
    public string Layer { get; set; } = "HDM_设计路面线";
    public bool IsEnvelope { get; set; } = true;
    public LinkLabelMode LinkLabel { get; set; } = LinkLabelMode.CrossSlope;
    public double MinLabelLen { get; set; } = 0.5;
    public PartStep Clone() => (PartStep)MemberwiseClone();
}
public class SectionPartDoc
{
    public string Name { get; set; } = "标准公路双幅断面";
    public List<PartParam> Parameters { get; set; } = new();
    public List<PartStep> RightSteps { get; set; } = new();
    public List<PartStep> LeftSteps { get; set; } = new();
    public List<PartShape> Shapes { get; set; } = new();
    public void MirrorRightToLeft() { LeftSteps = RightSteps.Select(s => s.Clone()).ToList(); Shapes.RemoveAll(x => !x.IsRightSide); foreach (var sh in Shapes.Where(x => x.IsRightSide).ToList()) { var c = sh.Clone(); c.IsRightSide = false; Shapes.Add(c); } }
    public void MirrorLeftToRight() { RightSteps = LeftSteps.Select(s => s.Clone()).ToList(); Shapes.RemoveAll(x => x.IsRightSide); foreach (var sh in Shapes.Where(x => !x.IsRightSide).ToList()) { var c = sh.Clone(); c.IsRightSide = true; Shapes.Add(c); } }
    public string ToJson() { using var ms = new MemoryStream(); new DataContractJsonSerializer(typeof(SectionPartDoc)).WriteObject(ms, this); return Encoding.UTF8.GetString(ms.ToArray()); }
    public static SectionPartDoc FromJson(string json) { using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)); return (SectionPartDoc)(new DataContractJsonSerializer(typeof(SectionPartDoc)).ReadObject(ms) ?? new SectionPartDoc()); }
    public static SectionPartDoc CreateDefaultPreset()
    {
        var doc = new SectionPartDoc
        {
            Name = "路缘石+挖方梯形边沟+填方多级放坡",
            Parameters = new List<PartParam> { new() { Name = "FillM", Label = "填坡率(1:m)", Value = 1.5 }, new() { Name = "CutM", Label = "挖坡率(1:m)", Value = 1.0 } },
            RightSteps = new List<PartStep>
            {
                new() { Id = "P1", FromId = "Origin", Mode = StepMode.WidthSlope, Arg1 = "W1", Arg2 = "S1", PointCode = "行车道边", AnnoWhere = PointAnnoWhere.Both, AnnoWhat = PointAnnoWhat.OffsetAndElev, LinkCode = "Top", Layer = "HDM_设计路面线", IsEnvelope = true, LinkLabel = LinkLabelMode.CrossSlope },
                new() { Id = "C1", FromId = "P1", Mode = StepMode.DeltaXY, Arg1 = "0", Arg2 = "0.15", PointCode = "缘石顶", AnnoWhere = PointAnnoWhere.None, LinkCode = "Curb", Layer = "HDM_附属构造", IsEnvelope = false, LinkLabel = LinkLabelMode.None },
                new() { Id = "C2", FromId = "C1", Mode = StepMode.DeltaXY, Arg1 = "0.12", Arg2 = "0", PointCode = "缘石外", AnnoWhere = PointAnnoWhere.None, LinkCode = "Curb", Layer = "HDM_附属构造", IsEnvelope = false, LinkLabel = LinkLabelMode.None },
                new() { Id = "C3", FromId = "C2", Mode = StepMode.DeltaXY, Arg1 = "0.03", Arg2 = "-0.15", PointCode = "缘石脚", AnnoWhere = PointAnnoWhere.None, LinkCode = "Curb", Layer = "HDM_附属构造", IsEnvelope = false, LinkLabel = LinkLabelMode.None },
                new() { Id = "P2", FromId = "P1", Mode = StepMode.WidthSlope, Arg1 = "W2", Arg2 = "S2", PointCode = "土路肩", AnnoWhere = PointAnnoWhere.DataBand, AnnoWhat = PointAnnoWhat.OffsetAndElev, LinkCode = "Top", Layer = "HDM_设计路面线", IsEnvelope = true, LinkLabel = LinkLabelMode.CrossSlope },
                new() { Id = "S_Fill", FromId = "P2", Mode = StepMode.Daylight, Condition = StepCondition.FillOnly, Arg1 = "1.5,1.75", Arg2 = "8,10", PointCode = "坡脚", AnnoWhere = PointAnnoWhere.Both, AnnoWhat = PointAnnoWhat.CodeAndElev, LinkCode = "Slope", Layer = "HDM_设计边坡线", IsEnvelope = true, LinkLabel = LinkLabelMode.SlopeRatio },
                new() { Id = "D1", FromId = "P2", Mode = StepMode.DeltaXY, Condition = StepCondition.CutOnly, Arg1 = "0.3", Arg2 = "-0.6", PointCode = "沟底内", AnnoWhere = PointAnnoWhere.None, LinkCode = "Ditch", Layer = "HDM_设计边坡线", IsEnvelope = true, LinkLabel = LinkLabelMode.None },
                new() { Id = "D2", FromId = "D1", Mode = StepMode.DeltaXY, Condition = StepCondition.CutOnly, Arg1 = "0.6", Arg2 = "0", PointCode = "沟底外", AnnoWhere = PointAnnoWhere.None, LinkCode = "Ditch", Layer = "HDM_设计边坡线", IsEnvelope = true, LinkLabel = LinkLabelMode.None },
                new() { Id = "D3", FromId = "D2", Mode = StepMode.DeltaXY, Condition = StepCondition.CutOnly, Arg1 = "0.3", Arg2 = "0.6", PointCode = "沟顶外", AnnoWhere = PointAnnoWhere.DataBand, AnnoWhat = PointAnnoWhat.OffsetAndElev, LinkCode = "Ditch", Layer = "HDM_设计边坡线", IsEnvelope = true, LinkLabel = LinkLabelMode.None },
                new() { Id = "S_Cut", FromId = "D3", Mode = StepMode.Daylight, Condition = StepCondition.CutOnly, Arg1 = "1.0,1.25", Arg2 = "10,12", PointCode = "坡口", AnnoWhere = PointAnnoWhere.Both, AnnoWhat = PointAnnoWhat.CodeAndElev, LinkCode = "Slope", Layer = "HDM_设计边坡线", IsEnvelope = true, LinkLabel = LinkLabelMode.SlopeRatio }
            },
            Shapes = new List<PartShape> { new() { Name = "C25路缘石", IsRightSide = true, PointIds = "P1,C1,C2,C3", Layer = "HDM_附属构造", HatchPattern = "AR-CONC", ShowAreaOnCad = true, DeductFromEarthwork = true } }
        };
        doc.MirrorRightToLeft();
        return doc;
    }
}
public class EvalPoint { public string Id = ""; public double X, Y; public string Code = ""; public PointAnnoWhere AnnoWhere; public PointAnnoWhat AnnoWhat; public string Prefix = ""; public bool IsRight; }
public class EvalLink { public double X1, Y1, X2, Y2; public string Code = "", Layer = ""; public bool IsEnvelope; public LinkLabelMode LabelMode; public double MinLabelLen; }
public class EvalShape { public string Name = "", Layer = "", Hatch = ""; public bool ShowArea; public List<(double X, double Y)> Pts = new(); public double Area; }
public class EvalResult { public List<EvalPoint> Points = new(); public List<EvalLink> Links = new(); public List<EvalShape> Shapes = new(); public List<(double X, double Y)> Ground = new(), Cleared = new(); public double FillArea, CutArea, ClearArea; }

public static class ComposerEvaluator
{
    private static double EvalExpr(string expr, Dictionary<string, double> vars)
    {
        if (string.IsNullOrWhiteSpace(expr)) return 0;
        string s = expr.Trim();
        foreach (var kv in vars.OrderByDescending(k => k.Key.Length))
            s = Regex.Replace(s, $@"\b{Regex.Escape(kv.Key)}\b", kv.Value.ToString(CultureInfo.InvariantCulture));
        try { return Convert.ToDouble(new DataTable().Compute(s, ""), CultureInfo.InvariantCulture); } catch { return 0; }
    }
    private static double GroundYAt(List<(double X, double Y)> gnd, double x)
    {
        if (gnd.Count == 0) return 0;
        if (x <= gnd[0].X) return gnd[0].Y;
        if (x >= gnd[gnd.Count - 1].X) return gnd[gnd.Count - 1].Y;
        for (int i = 0; i < gnd.Count - 1; i++)
            if (x >= gnd[i].X && x <= gnd[i + 1].X) { double dx = gnd[i + 1].X - gnd[i].X; return Math.Abs(dx) < 1e-9 ? gnd[i].Y : gnd[i].Y + (gnd[i + 1].Y - gnd[i].Y) * (x - gnd[i].X) / dx; }
        return gnd[gnd.Count - 1].Y;
    }
    public static EvalResult Simulate(SectionPartDoc doc, double groundCenterY, double groundSlopePct, double[][]? rightSlabs = null, double[][]? leftSlabs = null, double rightStructSlope = -2.0, double leftStructSlope = -2.0, double clearDepth = 0.30, double[][]? customGround = null)
    {
        var res = new EvalResult();
        if (customGround != null && customGround.Length >= 2) { foreach (var g in customGround) { res.Ground.Add((g[0], g[1])); res.Cleared.Add((g[0], g[1] - Math.Abs(clearDepth))); } }
        else { for (double gx = -45; gx <= 45; gx += 1.0) { double gy = groundCenterY + gx * (groundSlopePct / 100.0); res.Ground.Add((gx, gy)); res.Cleared.Add((gx, gy - Math.Abs(clearDepth))); } }
        var baseVars = doc.Parameters.ToDictionary(p => p.Name, p => p.Value, StringComparer.OrdinalIgnoreCase);
        void RunSide(List<PartStep> steps, bool isRight)
        {
            double dir = isRight ? 1.0 : -1.0;
            var slabs = (isRight ? rightSlabs : leftSlabs) ?? new[] { new[] { 3.75, -2.0 }, new[] { 0.75, -3.0 } };
            var vars = new Dictionary<string, double>(baseVars, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < slabs.Length; i++) { vars[$"W{i + 1}"] = slabs[i][0]; vars[$"S{i + 1}"] = slabs[i][1]; }
            vars["SuperElev"] = vars["LaneSlope"] = slabs.Length > 0 ? slabs[0][1] : -2.0;
            vars["ShoulderSlope"] = slabs.Length > 1 ? slabs[1][1] : -3.0;
            vars["StructSlope"] = isRight ? rightStructSlope : leftStructSlope;
            var ptMap = new Dictionary<string, (double X, double Y)>(StringComparer.OrdinalIgnoreCase) { ["Origin"] = (0, 0) };
            res.Points.Add(new EvalPoint { Id = "Origin", X = 0, Y = 0, Code = "路中", AnnoWhere = PointAnnoWhere.Both, AnnoWhat = PointAnnoWhat.CodeAndElev, IsRight = isRight });
            foreach (var st in steps)
            {
                if (!ptMap.TryGetValue(st.FromId, out var p0)) continue;
                bool isFill = p0.Y >= GroundYAt(res.Ground, p0.X) - 1e-4;
                if ((st.Condition == StepCondition.FillOnly && !isFill) || (st.Condition == StepCondition.CutOnly && isFill)) continue;
                if (st.Mode == StepMode.WidthSlope || st.Mode == StepMode.DeltaXY)
                {
                    double a1 = EvalExpr(st.Arg1, vars), a2 = EvalExpr(st.Arg2, vars);
                    double nx = p0.X + dir * a1, ny = p0.Y + (st.Mode == StepMode.WidthSlope ? a1 * (a2 / 100.0) : a2);
                    ptMap[st.Id] = (nx, ny);
                    res.Points.Add(new EvalPoint { Id = st.Id, X = nx, Y = ny, Code = st.PointCode, AnnoWhere = st.AnnoWhere, AnnoWhat = st.AnnoWhat, Prefix = st.AnnoPrefix, IsRight = isRight });
                    res.Links.Add(new EvalLink { X1 = p0.X, Y1 = p0.Y, X2 = nx, Y2 = ny, Code = st.LinkCode, Layer = st.Layer, IsEnvelope = st.IsEnvelope, LabelMode = st.LinkLabel, MinLabelLen = st.MinLabelLen });
                }
                else if (st.Mode == StepMode.Daylight)
                {
                    var mArr = st.Arg1.Split(',').Select(x => Math.Max(0.05, EvalExpr(x, vars))).ToArray();
                    var hArr = st.Arg2.Split(',').Select(x => Math.Max(0.5, EvalExpr(x, vars))).ToArray();
                    double bw = Math.Max(0, EvalExpr(st.BenchW, vars)), bs = EvalExpr(st.BenchS, vars), sgn = isFill ? -1.0 : 1.0, cx = p0.X, cy = p0.Y;
                    for (int tier = 0; tier < 6; tier++)
                    {
                        double m = mArr[Math.Min(tier, mArr.Length - 1)], maxH = hArr[Math.Min(tier, hArr.Length - 1)], endX = cx + dir * maxH * m, endY = cy + sgn * maxH; bool hit = false;
                        for (int k = 1; k <= 200; k++) { double t = k / 200.0, tx = cx + (endX - cx) * t, ty = cy + (endY - cy) * t, gty = GroundYAt(res.Ground, tx); if ((isFill && ty <= gty) || (!isFill && ty >= gty)) { res.Links.Add(new EvalLink { X1 = cx, Y1 = cy, X2 = tx, Y2 = gty, Code = st.LinkCode, Layer = st.Layer, IsEnvelope = true, LabelMode = st.LinkLabel, MinLabelLen = st.MinLabelLen }); ptMap[st.Id] = (tx, gty); res.Points.Add(new EvalPoint { Id = st.Id, X = tx, Y = gty, Code = st.PointCode, AnnoWhere = st.AnnoWhere, AnnoWhat = st.AnnoWhat, Prefix = st.AnnoPrefix, IsRight = isRight }); hit = true; break; } }
                        if (hit) break;
                        res.Links.Add(new EvalLink { X1 = cx, Y1 = cy, X2 = endX, Y2 = endY, Code = st.LinkCode, Layer = st.Layer, IsEnvelope = true, LabelMode = st.LinkLabel, MinLabelLen = st.MinLabelLen });
                        cx = endX; cy = endY;
                        if (bw > 0) { double bx = cx + dir * bw, by = cy + bw * (bs / 100.0); res.Links.Add(new EvalLink { X1 = cx, Y1 = cy, X2 = bx, Y2 = by, Code = "Bench", Layer = st.Layer, IsEnvelope = true, LabelMode = LinkLabelMode.CrossSlope, MinLabelLen = st.MinLabelLen }); cx = bx; cy = by; }
                    }
                }
            }
            foreach (var sh in doc.Shapes.Where(x => x.IsRightSide == isRight))
            {
                var pts = sh.PointIds.Split(new[] { ',', '，', ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(id => ptMap.ContainsKey(id.Trim())).Select(id => ptMap[id.Trim()]).ToList();
                if (pts.Count >= 3) { double a = 0; for (int i = 0; i < pts.Count; i++) { var p = pts[i]; var q = pts[(i + 1) % pts.Count]; a += p.X * q.Y - q.X * p.Y; } res.Shapes.Add(new EvalShape { Name = sh.Name, Layer = sh.Layer, Hatch = sh.HatchPattern, ShowArea = sh.ShowAreaOnCad, Pts = pts, Area = Math.Abs(a) * 0.5 }); }
            }
        }
        RunSide(doc.RightSteps, true); RunSide(doc.LeftSteps, false);
        var env = res.Links.Where(l => l.IsEnvelope).ToList();
        var ded = doc.Shapes.Where(sh => sh.DeductFromEarthwork).Select(sh => res.Shapes.FirstOrDefault(rs => rs.Name == sh.Name && rs.Pts.Count >= 3)).Where(rs => rs != null).ToList();
        if (env.Count > 0)
        {
            double x0 = env.Min(l => Math.Min(l.X1, l.X2)), x1 = env.Max(l => Math.Max(l.X1, l.X2));
            res.ClearArea = Math.Max(0, (x1 - x0) * Math.Abs(clearDepth));
            for (double x = x0; x < x1; x += 0.05) { double xm = x + 0.025; var hl = env.FirstOrDefault(l => (xm >= l.X1 && xm <= l.X2) || (xm >= l.X2 && xm <= l.X1)); if (hl == null) continue; double t = Math.Abs(hl.X2 - hl.X1) < 1e-9 ? 0 : (xm - hl.X1) / (hl.X2 - hl.X1); double dy = hl.Y1 + (hl.Y2 - hl.Y1) * t - GroundYAt(res.Cleared, xm); if (dy > 0) res.FillArea += dy * 0.05; else res.CutArea += -dy * 0.05; foreach (var sh in ded) { var ys = new List<double>(); for (int i = 0; i < sh!.Pts.Count; i++) { var a = sh.Pts[i]; var b = sh.Pts[(i + 1) % sh.Pts.Count]; if ((xm >= a.X && xm <= b.X) || (xm >= b.X && xm <= a.X)) { double dx = b.X - a.X; ys.Add(Math.Abs(dx) < 1e-9 ? a.Y : a.Y + (b.Y - a.Y) * (xm - a.X) / dx); } } if (ys.Count >= 2) { double hDed = ys.Max() - ys.Min(); if (dy > 0) res.FillArea = Math.Max(0, res.FillArea - hDed * 0.05); else res.CutArea = Math.Max(0, res.CutArea - hDed * 0.05); } } }
        }
        return res;
    }
}
