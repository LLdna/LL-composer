using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace LLComposer;

public partial class MainWindow : Window
{
    private SectionPartDoc _doc = SectionPartDoc.CreateDefaultPreset();
    private double _zoom = 1.0, _panX = 0, _panY = 0; private Point? _dragStart;

    public MainWindow()
    {
        InitializeComponent();
        BindAll();
        Loaded += (_, _) => Redraw();
        PreviewCanvas.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { _zoom = 1; _panX = _panY = 0; Redraw(); } else { _dragStart = e.GetPosition(PreviewCanvas); PreviewCanvas.CaptureMouse(); } };
        PreviewCanvas.MouseLeftButtonUp += (_, _) => { _dragStart = null; PreviewCanvas.ReleaseMouseCapture(); };
        PreviewCanvas.MouseMove += (_, e) => { if (_dragStart.HasValue) { var cur = e.GetPosition(PreviewCanvas); _panX += cur.X - _dragStart.Value.X; _panY += cur.Y - _dragStart.Value.Y; _dragStart = cur; Redraw(); } };
    }

    private void BindAll()
    {
        DgRight.ItemsSource = null; DgRight.ItemsSource = _doc.RightSteps;
        DgLeft.ItemsSource = null; DgLeft.ItemsSource = _doc.LeftSteps;
        DgParams.ItemsSource = null; DgParams.ItemsSource = _doc.Parameters;
        DgShapes.ItemsSource = null; DgShapes.ItemsSource = _doc.Shapes;
        Redraw();
    }

    private void OnNewPreset(object s, RoutedEventArgs e) { _doc = SectionPartDoc.CreateDefaultPreset(); BindAll(); }
    private void OnOpen(object s, RoutedEventArgs e) { var d = new OpenFileDialog { Filter = "LL部件 (*.llpart)|*.llpart|JSON|*.json" }; if (d.ShowDialog() == true) { _doc = SectionPartDoc.FromJson(File.ReadAllText(d.FileName)); BindAll(); } }
    private void OnSave(object s, RoutedEventArgs e) { var d = new SaveFileDialog { Filter = "LL部件 (*.llpart)|*.llpart", FileName = _doc.Name + ".llpart" }; if (d.ShowDialog() == true) File.WriteAllText(d.FileName, _doc.ToJson()); }
    private void OnMirrorR2L(object s, RoutedEventArgs e) { _doc.MirrorRightToLeft(); BindAll(); }
    private void OnMirrorL2R(object s, RoutedEventArgs e) { _doc.MirrorLeftToRight(); BindAll(); }
    private void OnGridEdited(object s, DataGridCellEditEndingEventArgs e) => Dispatcher.BeginInvoke(new Action(Redraw));
    private void OnSimChanged(object s, RoutedEventArgs e) { if (IsLoaded) Redraw(); }
    private void OnCanvasWheel(object s, MouseWheelEventArgs e) { _zoom = Math.Max(0.2, Math.Min(10.0, _zoom * (e.Delta > 0 ? 1.15 : 0.87))); Redraw(); }
    private void EditStep(List<PartStep> list, DataGrid dg, int op)
    {
        int i = dg.SelectedIndex;
        if (op == 0) list.Add(new PartStep { Id = "P" + (list.Count + 1), FromId = list.LastOrDefault()?.Id ?? "Origin" });
        else if (op == 1 && i >= 0) list.RemoveAt(i);
        else if (op == 2 && i > 0) (list[i], list[i - 1]) = (list[i - 1], list[i]);
        else if (op == 3 && i >= 0 && i < list.Count - 1) (list[i], list[i + 1]) = (list[i + 1], list[i]);
        BindAll();
    }
    private void OnAddR(object s, RoutedEventArgs e) => EditStep(_doc.RightSteps, DgRight, 0);
    private void OnDelR(object s, RoutedEventArgs e) => EditStep(_doc.RightSteps, DgRight, 1);
    private void OnUpR(object s, RoutedEventArgs e) => EditStep(_doc.RightSteps, DgRight, 2);
    private void OnDownR(object s, RoutedEventArgs e) => EditStep(_doc.RightSteps, DgRight, 3);
    private void OnAddL(object s, RoutedEventArgs e) => EditStep(_doc.LeftSteps, DgLeft, 0);
    private void OnDelL(object s, RoutedEventArgs e) => EditStep(_doc.LeftSteps, DgLeft, 1);
    private void OnUpL(object s, RoutedEventArgs e) => EditStep(_doc.LeftSteps, DgLeft, 2);
    private void OnDownL(object s, RoutedEventArgs e) => EditStep(_doc.LeftSteps, DgLeft, 3);
    private void OnAddParam(object s, RoutedEventArgs e) { _doc.Parameters.Add(new PartParam { Name = "P" + (_doc.Parameters.Count + 1) }); BindAll(); }
    private void OnDelParam(object s, RoutedEventArgs e) { if (DgParams.SelectedIndex >= 0) { _doc.Parameters.RemoveAt(DgParams.SelectedIndex); BindAll(); } }
    private void OnAddShape(object s, RoutedEventArgs e) { _doc.Shapes.Add(new PartShape()); BindAll(); }
    private void OnDelShape(object s, RoutedEventArgs e) { if (DgShapes.SelectedIndex >= 0) { _doc.Shapes.RemoveAt(DgShapes.SelectedIndex); BindAll(); } }
    private void Redraw()
    {
        if (PreviewCanvas == null || PreviewCanvas.ActualWidth < 20) return;
        TxtGndY.Text = SlGndY.Value.ToString("0.0"); TxtGndS.Text = SlGndS.Value.ToString("0.0");
        TxtSupR.Text = SlSupR.Value.ToString("0.0"); TxtSupL.Text = SlSupL.Value.ToString("0.0"); TxtShld.Text = SlShld.Value.ToString("0.0"); TxtMed.Text = SlMed.Value.ToString("0.0");
        var res = ComposerEvaluator.Simulate(_doc, SlGndY.Value, SlGndS.Value, new[] { new[] { SlMed.Value, SlSupR.Value }, new[] { 0.75, SlShld.Value } }, new[] { new[] { SlMed.Value, SlSupL.Value }, new[] { 0.75, SlShld.Value } }, SlSupR.Value, SlSupL.Value, 0.30);
        string shTxt = string.Join(" | ", res.Shapes.Select(x => $"{x.Name}:{x.Area:F3}㎡"));
        TxtStats.Text = $"填方(净): {res.FillArea:F3}㎡   挖方(净): {res.CutArea:F3}㎡   清表: {res.ClearArea:F3}㎡" + (shTxt.Length > 0 ? $"   [{shTxt}]" : "");

        PreviewCanvas.Children.Clear();
        double w = PreviewCanvas.ActualWidth, h = PreviewCanvas.ActualHeight;
        double sc = Math.Min(w / 24.0, h / 14.0) * _zoom;
        Point ToPx(double x, double y) => new(w * 0.5 + _panX + x * sc, h * 0.45 + _panY - y * sc);

        // 地面线
        var gPl = new Polyline { Stroke = Brushes.Gray, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 4, 3 } };
        foreach (var g in res.Ground) gPl.Points.Add(ToPx(g.X, g.Y));
        PreviewCanvas.Children.Add(gPl);
        var cPl = new Polyline { Stroke = Brushes.Magenta, StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 3, 3 } };
        foreach (var c in res.Cleared) cPl.Points.Add(ToPx(c.X, c.Y));
        PreviewCanvas.Children.Add(cPl);

        // 闭合实体填充
        foreach (var sh in res.Shapes)
        {
            var pg = new Polygon { Fill = new SolidColorBrush(Color.FromArgb(90, 56, 189, 248)), Stroke = Brushes.DeepSkyBlue, StrokeThickness = 1.5 };
            foreach (var pt in sh.Pts) pg.Points.Add(ToPx(pt.X, pt.Y));
            PreviewCanvas.Children.Add(pg);
        }

        // 闭合实体重心面积标注
        foreach (var sh in res.Shapes) {
            if (!sh.ShowArea || sh.Pts.Count < 3) continue;
            var c = ToPx(sh.Pts.Average(q => q.X), sh.Pts.Average(q => q.Y));
            var tb = new TextBlock { Text = $"{sh.Name}\n{sh.Area:F3}㎡", Foreground = Brushes.Cyan, FontSize = 9 };
            Canvas.SetLeft(tb, c.X - 18); Canvas.SetTop(tb, c.Y - 12); PreviewCanvas.Children.Add(tb);
        }
        // 连线与坡度标注（受 MinLabelLen 过滤防重叠）
        foreach (var lk in res.Links) {
            var p1 = ToPx(lk.X1, lk.Y1); var p2 = ToPx(lk.X2, lk.Y2);
            PreviewCanvas.Children.Add(new Line { X1 = p1.X, Y1 = p1.Y, X2 = p2.X, Y2 = p2.Y, Stroke = lk.IsEnvelope ? Brushes.LimeGreen : Brushes.Orange, StrokeThickness = lk.IsEnvelope ? 2.2 : 1.5 });
            double dx = lk.X2 - lk.X1, dy = lk.Y2 - lk.Y1, len = Math.Sqrt(dx * dx + dy * dy);
            if (lk.LabelMode != LinkLabelMode.None && len >= lk.MinLabelLen) {
                string lbl = lk.LabelMode == LinkLabelMode.CrossSlope ? $"{Math.Abs(dy / dx) * 100:F1}%" : (lk.LabelMode == LinkLabelMode.SlopeRatio && Math.Abs(dy) > 0.05 ? $"1:{Math.Abs(dx / dy):F2}" : (lk.LabelMode == LinkLabelMode.HeightDiff ? $"ΔH={Math.Abs(dy):F2}m" : $"{len:F2}m"));
                var tb = new TextBlock { Text = lbl, Foreground = Brushes.Gold, FontSize = 10 };
                Canvas.SetLeft(tb, (p1.X + p2.X) * 0.5 - 12); Canvas.SetTop(tb, (p1.Y + p2.Y) * 0.5 - 15); PreviewCanvas.Children.Add(tb);
            }
        }
        // 节点圆点 + Civil 3D 原位引线标注与资料栏标记
        foreach (var pt in res.Points) {
            var p = ToPx(pt.X, pt.Y);
            bool hasInPlace = pt.AnnoWhere == PointAnnoWhere.InPlace || pt.AnnoWhere == PointAnnoWhere.Both;
            bool hasBand = pt.AnnoWhere == PointAnnoWhere.DataBand || pt.AnnoWhere == PointAnnoWhere.Both;
            var dot = new Ellipse { Width = 6, Height = 6, Fill = hasInPlace ? Brushes.Yellow : (hasBand ? Brushes.DeepSkyBlue : Brushes.White) };
            Canvas.SetLeft(dot, p.X - 3); Canvas.SetTop(dot, p.Y - 3); PreviewCanvas.Children.Add(dot);
            string tag = pt.Id;
            if (hasInPlace) {
                string val = pt.AnnoWhat == PointAnnoWhat.ElevOnly ? $"{pt.Y:F3}" : (pt.AnnoWhat == PointAnnoWhat.OffsetOnly ? $"{Math.Abs(pt.X):F2}" : (pt.AnnoWhat == PointAnnoWhat.CodeAndElev ? $"{pt.Code} {pt.Y:F3}" : $"{Math.Abs(pt.X):F2}/{pt.Y:F3}"));
                tag = $"{pt.Prefix}{val}";
                PreviewCanvas.Children.Add(new Line { X1 = p.X, Y1 = p.Y, X2 = p.X, Y2 = p.Y - 18, Stroke = Brushes.Yellow, StrokeThickness = 1 });
            }
            var tb = new TextBlock { Text = tag, Foreground = hasInPlace ? Brushes.Yellow : Brushes.LightCyan, FontSize = 9 };
            Canvas.SetLeft(tb, p.X + 3); Canvas.SetTop(tb, p.Y - (hasInPlace ? 28 : 14)); PreviewCanvas.Children.Add(tb);
        }
    }
}
