using AeroMod.Domain.Entities;
using AeroMod.Domain.Models.Visualization;
using AeroMod.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace AeroMod.UI.Views
{
    public enum GraphEditorTool
    {
        None,
        AddNode,
        ConnectBranch,
        MoveNode,
        MeasureDistance,
        MeasureAngle,
        MeasureRoute,
        AnnotationText,
        AnnotationRectangle,
        AnnotationArrow,
        AnnotationLine,
        AnnotationPolyline
    }

    public enum GraphEntityKind
    {
        Branch,
        Node,
        Fan,
        Damper,
        Equipment,
        Sensor,
        Annotation,
        Crosscut
    }

    public sealed class GraphEntityEventArgs : EventArgs
    {
        public GraphEntityEventArgs(GraphEntityKind kind, int id, object? model)
        {
            Kind = kind;
            Id = id;
            Model = model;
        }

        public GraphEntityKind Kind { get; }
        public int Id { get; }
        public object? Model { get; }
    }

    public sealed class MeasurementEventArgs : EventArgs
    {
        public MeasurementEventArgs(GraphEditorTool tool, IReadOnlyList<Point> points, double value, double? secondary = null)
        {
            Tool = tool;
            Points = points;
            Value = value;
            Secondary = secondary;
        }

        public GraphEditorTool Tool { get; }
        public IReadOnlyList<Point> Points { get; }
        public double Value { get; }
        public double? Secondary { get; }
    }

    internal sealed class GraphElementVisual : DrawingVisual
    {
        public GraphElementVisual(GraphEntityKind kind, int id, object? model)
        {
            Kind = kind;
            Id = id;
            Model = model;
        }

        public GraphEntityKind Kind { get; }
        public int Id { get; }
        public object? Model { get; }
        public Geometry? HitGeometry { get; set; }

        protected override HitTestResult HitTestCore(PointHitTestParameters parameters)
        {
            if (HitGeometry != null && HitGeometry.FillContains(parameters.HitPoint))
                return new PointHitTestResult(this, parameters.HitPoint);

            return base.HitTestCore(parameters);
        }
    }

    public sealed class Graph2DViewport : FrameworkElement
    {
        private readonly VisualCollection _visuals;
        private readonly ContainerVisual _sceneRoot = new();
        private readonly DrawingVisual _horizontalRuler = new();
        private readonly DrawingVisual _verticalRuler = new();
        private readonly DrawingVisual _selectionVisual = new();
        private readonly DrawingVisual _hoverVisual = new();
        private readonly DrawingVisual _toolVisual = new();
        private readonly Dictionary<int, GraphElementVisual> _branchVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _nodeVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _fanVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _equipmentVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _sensorVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _damperVisuals = new();
        private readonly Dictionary<int, GraphElementVisual> _annotationVisuals = new();
        private readonly Typeface _typeface = new("Segoe UI");

        private MainWindowViewModel? _viewModel;
        private double _scale = 1.0;
        private Vector _offset = new(0, 0);
        private bool _isPanning;
        private Point _panStart;
        private Point _contextWorldPoint;
        private GraphEditorTool _tool = GraphEditorTool.None;
        private readonly List<Point> _toolPoints = new();
        private int? _pendingBranchNode;
        private int? _movingNodeId;
        private Point _movingNodeWorld;
        private int? _hoverId;
        private GraphEntityKind? _hoverKind;
        private int? _selectedId;
        private GraphEntityKind? _selectedKind;

        public Graph2DViewport()
        {
            ClipToBounds = true;
            Focusable = true;

            _visuals = new VisualCollection(this)
            {
                _sceneRoot,
                _horizontalRuler,
                _verticalRuler,
                _selectionVisual,
                _hoverVisual,
                _toolVisual
            };

            MouseWheel += OnMouseWheel;
            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            MouseLeave += (_, __) => ClearHover();
        }

        public event EventHandler<Point>? MouseWorldPositionChanged;
        public event EventHandler<Point>? ContextRequested;
        public event EventHandler<GraphEntityEventArgs>? EntitySelected;
        public event EventHandler<GraphEntityEventArgs>? EntityDoubleClicked;
        public event EventHandler<MeasurementEventArgs>? MeasurementCompleted;
        public event EventHandler<GraphEditorTool>? ToolChanged;

        public Point LastContextWorldPoint => _contextWorldPoint;

        public MainWindowViewModel? ViewModel
        {
            get => _viewModel;
            set
            {
                if (_viewModel == value) return;
                DetachViewModel();
                _viewModel = value;
                AttachViewModel();
                RefreshScene();
            }
        }

        public GraphEditorTool CurrentTool => _tool;

        protected override int VisualChildrenCount => _visuals.Count;

        protected override Visual GetVisualChild(int index) => _visuals[index];

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            DrawRulers();
        }

        public void SetTool(GraphEditorTool tool)
        {
            _tool = tool;
            _toolPoints.Clear();
            _pendingBranchNode = null;
            _movingNodeId = null;
            using var dc = _toolVisual.RenderOpen();
            ToolChanged?.Invoke(this, _tool);
        }

        public void RefreshScene()
        {
            BuildScene();
            UpdateSelectionVisual();
            DrawRulers();
        }

        public void FocusEntity(int id)
        {
            if (_branchVisuals.TryGetValue(id, out var br))
                HighlightSelection(br.Kind, id);
            else if (_nodeVisuals.TryGetValue(id, out var node))
                HighlightSelection(node.Kind, id);
            else if (_fanVisuals.TryGetValue(id, out var fan))
                HighlightSelection(fan.Kind, id);
            else if (_equipmentVisuals.TryGetValue(id, out var eq))
                HighlightSelection(eq.Kind, id);
            else if (_sensorVisuals.TryGetValue(id, out var sensor))
                HighlightSelection(sensor.Kind, id);
            else if (_damperVisuals.TryGetValue(id, out var damper))
                HighlightSelection(damper.Kind, id);
            else if (_annotationVisuals.TryGetValue(id, out var annotation))
                HighlightSelection(annotation.Kind, id);
        }

        private void AttachViewModel()
        {
            if (_viewModel == null) return;

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.SelectedEntityChanged += OnSelectedEntityChanged;
            Subscribe(_viewModel.Branches, OnCollectionChanged);
            Subscribe(_viewModel.Nodes, OnCollectionChanged);
            Subscribe(_viewModel.Fans, OnCollectionChanged);
            Subscribe(_viewModel.Dampers, OnCollectionChanged);
            Subscribe(_viewModel.Equipments, OnCollectionChanged);
            Subscribe(_viewModel.Sensors, OnCollectionChanged);
            Subscribe(_viewModel.Annotations, OnCollectionChanged);
        }

        private void DetachViewModel()
        {
            if (_viewModel == null) return;

            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.SelectedEntityChanged -= OnSelectedEntityChanged;
            Unsubscribe(_viewModel.Branches, OnCollectionChanged);
            Unsubscribe(_viewModel.Nodes, OnCollectionChanged);
            Unsubscribe(_viewModel.Fans, OnCollectionChanged);
            Unsubscribe(_viewModel.Dampers, OnCollectionChanged);
            Unsubscribe(_viewModel.Equipments, OnCollectionChanged);
            Unsubscribe(_viewModel.Sensors, OnCollectionChanged);
            Unsubscribe(_viewModel.Annotations, OnCollectionChanged);
        }

        private static void Subscribe(INotifyCollectionChanged collection, NotifyCollectionChangedEventHandler handler)
        {
            collection.CollectionChanged += handler;
        }

        private static void Unsubscribe(INotifyCollectionChanged collection, NotifyCollectionChangedEventHandler handler)
        {
            collection.CollectionChanged -= handler;
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RefreshScene();
        }

        private void OnSelectedEntityChanged(object? sender, int? id)
        {
            if (id == null)
            {
                if (_toolPoints.Count > 0 && (
                    _tool == GraphEditorTool.MeasureDistance ||
                    _tool == GraphEditorTool.MeasureAngle ||
                    _tool == GraphEditorTool.MeasureRoute ||
                    _tool == GraphEditorTool.AnnotationArrow ||
                    _tool == GraphEditorTool.AnnotationLine ||
                    _tool == GraphEditorTool.AnnotationPolyline))
                    ClearSelection();
                return;
            }

            if (_branchVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Branch, id.Value);
            else if (_nodeVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Node, id.Value);
            else if (_fanVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Fan, id.Value);
            else if (_equipmentVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Equipment, id.Value);
            else if (_sensorVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Sensor, id.Value);
            else if (_damperVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Damper, id.Value);
            else if (_annotationVisuals.ContainsKey(id.Value)) HighlightSelection(GraphEntityKind.Annotation, id.Value);
            else
                _viewModel!.SelectedAnnotation = null;
        }

        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(MainWindowViewModel.LayerBranches):
                case nameof(MainWindowViewModel.LayerNodes):
                case nameof(MainWindowViewModel.LayerFans):
                case nameof(MainWindowViewModel.LayerDampers):
                case nameof(MainWindowViewModel.LayerEquipments):
                case nameof(MainWindowViewModel.LayerSensors):
                case nameof(MainWindowViewModel.LayerAnnotations):
                case nameof(MainWindowViewModel.LayerCrosscuts):
                case nameof(MainWindowViewModel.FilterActiveBranches):
                case nameof(MainWindowViewModel.FilterCritical):
                case nameof(MainWindowViewModel.ShowCriticalOnly):
                case nameof(MainWindowViewModel.Mode):
                    RefreshScene();
                    break;
            }
        }

        private void BuildScene()
        {
            _sceneRoot.Children.Clear();
            _branchVisuals.Clear();
            _nodeVisuals.Clear();
            _fanVisuals.Clear();
            _equipmentVisuals.Clear();
            _sensorVisuals.Clear();
            _damperVisuals.Clear();
            _annotationVisuals.Clear();

            DrawGrid();
            if (_viewModel == null) return;

            var nodeMap = _viewModel.Nodes.ToDictionary(n => n.Id);

            if (_viewModel.LayerBranches) DrawBranches(nodeMap);
            if (_viewModel.LayerCrosscuts) DrawCrosscuts(nodeMap);
            if (_viewModel.LayerDampers) DrawDampers(nodeMap);
            if (_viewModel.LayerNodes) DrawNodes();
            if (_viewModel.LayerFans) DrawFans();
            if (_viewModel.LayerEquipments) DrawEquipments();
            if (_viewModel.LayerSensors) DrawSensors();
            if (_viewModel.LayerAnnotations) DrawAnnotations();

            ApplyTransform();
        }

        private void DrawGrid()
        {
            var visual = new DrawingVisual();
            using var dc = visual.RenderOpen();
            var bounds = new Rect(new Point(-1000, -1000), new Size(4000, 4000));
            dc.DrawRectangle(Brushes.WhiteSmoke, null, bounds);

            var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(40, 0, 0, 0)), 0.5);
            gridPen.Freeze();

            for (double x = -1000; x <= 3000; x += 50)
                dc.DrawLine(gridPen, new Point(x, -1000), new Point(x, 3000));

            for (double y = -1000; y <= 3000; y += 50)
                dc.DrawLine(gridPen, new Point(-1000, y), new Point(3000, y));

            _sceneRoot.Children.Add(visual);
        }

        private void DrawBranches(Dictionary<int, Node> nodeMap)
        {
            if (_viewModel == null) return;

            foreach (var branch in _viewModel.Branches)
            {
                if (!ShouldRenderBranch(branch))
                    continue;

                if (!nodeMap.TryGetValue(branch.StartNodeId, out var start) || !nodeMap.TryGetValue(branch.EndNodeId, out var end))
                    continue;

                var visual = new GraphElementVisual(GraphEntityKind.Branch, branch.Id, branch);
                using (var dc = visual.RenderOpen())
                {
                    var p1 = new Point(start.X, start.Y);
                    var p2 = new Point(end.X, end.Y);

                    var geometry = new StreamGeometry();
                    using (var gc = geometry.Open())
                    {
                        gc.BeginFigure(p1, false, false);
                        gc.LineTo(p2, true, false);
                    }
                    geometry.Freeze();

                    var thickness = branch.State == BranchState.Действующая ? 4.0 : 2.0;
                    var brush = CreateBranchBrush(branch, start, end);
                    var pen = new Pen(brush, thickness)
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round
                    };
                    if (branch.State == BranchState.Заглушена)
                        pen.DashStyle = DashStyles.Dash;
                    else if (branch.State == BranchState.Заглушена)
                        pen.DashStyle = DashStyles.Dot;

                    dc.DrawGeometry(null, pen, geometry);

                    visual.HitGeometry = geometry.GetWidenedPathGeometry(new Pen(Brushes.Transparent, thickness + 8));

                    DrawBranchArrows(dc, p1, p2, branch);

                    if (IsCritical(branch))
                        DrawCriticalGlow(dc, geometry, thickness + 14);

                    DrawBranchLabel(dc, branch, p1, p2);
                }

                _sceneRoot.Children.Add(visual);
                _branchVisuals[branch.Id] = visual;
            }
        }

        private void DrawBranchLabel(DrawingContext dc, Branch branch, Point p1, Point p2)
        {
            var center = new Point((p1.X + p2.X) / 2, (p1.Y + p2.Y) / 2);
            var label = $"{branch.Name}\nQ={branch.QCalc:0.##} м³/с";
            var ft = new FormattedText(label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, _typeface, 10, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var rect = new Rect(new Point(center.X + 6, center.Y + 6), new Size(ft.Width, ft.Height));
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), null, rect, 4, 4);
            dc.DrawText(ft, rect.TopLeft);
        }

        private void DrawBranchArrows(DrawingContext dc, Point p1, Point p2, Branch branch)
        {
            var vector = p2 - p1;
            if (vector.Length <= 1) return;
            vector.Normalize();
            var mid = new Point((p1.X + p2.X) / 2, (p1.Y + p2.Y) / 2);
            var arrowSize = 10 / _scale;
            var perpendicular = new Vector(-vector.Y, vector.X);

            void DrawArrow(Point basePoint)
            {
                var a = basePoint - vector * arrowSize + perpendicular * (arrowSize / 2);
                var b = basePoint - vector * arrowSize - perpendicular * (arrowSize / 2);
                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    ctx.BeginFigure(basePoint, true, true);
                    ctx.LineTo(a, true, false);
                    ctx.LineTo(b, true, false);
                }
                geo.Freeze();
                dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(180, 30, 30, 30)), null, geo);
            }

            var q = branch.QCalc;
            if (Math.Abs(q) < 1e-6) return;

            if (q >= 0)
            {
                DrawArrow(mid);
            }
            else
            {
                DrawArrow(mid + perpendicular * (arrowSize * 0.6));
                DrawArrow(mid - perpendicular * (arrowSize * 0.6));
            }
        }

        private void DrawCriticalGlow(DrawingContext dc, Geometry geometry, double width)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(80, 255, 0, 0)), width)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            dc.DrawGeometry(null, pen, geometry);
        }

        private bool ShouldRenderBranch(Branch branch)
        {
            if (_viewModel == null) return false;
            if (_viewModel.FilterActiveBranches && branch.State != BranchState.Действующая)
                return false;
            if (_viewModel.ShowCriticalOnly && !IsCritical(branch))
                return false;
            return true;
        }

        private bool IsCritical(Branch branch)
        {
            return branch.MethanePercent > 2.0 || branch.Depression > 1500 || branch.AirTemperature > 308;
        }

        private Brush CreateBranchBrush(Branch branch, Node start, Node end)
        {
            var mode = _viewModel?.Mode ?? VisualizationColorMode.Default;
            if (branch.IsReverseFlow)
            {
                var reverseBrush = new SolidColorBrush(Color.FromRgb(220, 60, 60));
                reverseBrush.Freeze();
                return reverseBrush;
            }
            var baseColor = mode switch
            {
                VisualizationColorMode.Methane => EvaluateGradient(branch.MethanePercent / 5.0),
                VisualizationColorMode.Gas => EvaluateGradient(Math.Max(branch.MethanePercent, branch.CO2Percent) / 5.0),
                VisualizationColorMode.Temperature => EvaluateGradient((branch.AirTemperature - 273) / 60.0),
                VisualizationColorMode.Pressure => EvaluateGradient(Math.Abs(branch.Depression) / 2000.0),
                VisualizationColorMode.Velocity => EvaluateGradient(Math.Abs(branch.AirVelocity) / 20.0),
                VisualizationColorMode.Critical => IsCritical(branch) ? Colors.Red : Colors.SteelBlue,
                _ => EvaluateGradient(Math.Abs(branch.QCalc) / 100.0)
            };

            var startColor = ApplyPressureTint(baseColor, start.Pressure);
            var endColor = ApplyPressureTint(baseColor, end.Pressure);

            var brush = new LinearGradientBrush(startColor, endColor, new Point(start.X, start.Y), new Point(end.X, end.Y))
            {
                MappingMode = BrushMappingMode.Absolute
            };
            brush.Freeze();
            return brush;
        }

        private static Color ApplyPressureTint(Color color, double pressure)
        {
            var range = Math.Clamp(pressure / 2000.0, -1.0, 1.0);
            return LerpColor(range >= 0 ? color : Colors.Black, range >= 0 ? Colors.White : color, Math.Abs(range));
        }

        private static Color EvaluateGradient(double value)
        {
            value = Math.Clamp(value, 0, 1);
            if (value < 0.33) return LerpColor(Colors.Blue, Colors.Green, value / 0.33);
            if (value < 0.66) return LerpColor(Colors.Green, Colors.Orange, (value - 0.33) / 0.33);
            return LerpColor(Colors.Orange, Colors.Red, (value - 0.66) / 0.34);
        }

        private static Color LerpColor(Color from, Color to, double t)
        {
            byte Lerp(byte a, byte b) => (byte)(a + (b - a) * t);
            return Color.FromArgb(Lerp(from.A, to.A), Lerp(from.R, to.R), Lerp(from.G, to.G), Lerp(from.B, to.B));
        }

        private void DrawNodes()
        {
            if (_viewModel == null) return;

            foreach (var node in _viewModel.Nodes)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Node, node.Id, node);
                using (var dc = visual.RenderOpen())
                {
                    var point = new Point(node.X, node.Y);
                    var radius = 6.0;
                    var fill = Brushes.DarkBlue;
                    if (_viewModel.ShowCriticalOnly && !IsNodeCritical(node))
                        continue;

                    dc.DrawEllipse(fill, new Pen(Brushes.Black, 1), point, radius, radius);

                    var ft = new FormattedText(node.Id.ToString(), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, _typeface, 10, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                    dc.DrawText(ft, new Point(point.X + 8, point.Y - 6));

                    visual.HitGeometry = new EllipseGeometry(point, radius + 4, radius + 4);
                }

                _sceneRoot.Children.Add(visual);
                _nodeVisuals[node.Id] = visual;
            }
        }

        private bool IsNodeCritical(Node node) => node.Pressure > 1500;

        private void DrawFans()
        {
            if (_viewModel == null) return;

            foreach (var fan in _viewModel.Fans)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Fan, fan.Id, fan);
                using (var dc = visual.RenderOpen())
                {
                    var p = new Point(fan.X, fan.Y);
                    var radius = 10.0;
                    var outline = fan.Type == FanType.Main ? Brushes.Firebrick : Brushes.DarkViolet;
                    dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(200, outline.Color.R, outline.Color.G, outline.Color.B)), new Pen(outline, 2), p, radius, radius);

                    double bladeAngle = Math.PI / 3;
                    for (int i = 0; i < 3; i++)
                    {
                        var angle = i * bladeAngle;
                        var a = new Point(p.X + Math.Cos(angle) * (radius - 2), p.Y + Math.Sin(angle) * (radius - 2));
                        dc.DrawLine(new Pen(Brushes.White, 1.5), p, a);
                    }

                    var text = new FormattedText("В", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, _typeface, 10, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                    dc.DrawText(text, new Point(p.X - text.Width / 2, p.Y - text.Height / 2));

                    visual.HitGeometry = new EllipseGeometry(p, radius + 4, radius + 4);
                }

                _sceneRoot.Children.Add(visual);
                _fanVisuals[fan.Id] = visual;
            }
        }

        private void DrawEquipments()
        {
            if (_viewModel == null) return;

            foreach (var eq in _viewModel.Equipments)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Equipment, eq.Id, eq);
                using (var dc = visual.RenderOpen())
                {
                    var rect = new Rect(eq.X - 8, eq.Y - 8, 16, 16);
                    var brush = new SolidColorBrush(Color.FromRgb(40, 120, 40));
                    dc.DrawRectangle(brush, new Pen(Brushes.Black, 1), rect);

                    var gear = new StreamGeometry();
                    using (var ctx = gear.Open())
                    {
                        ctx.BeginFigure(new Point(eq.X, eq.Y - 5), false, false);
                        ctx.LineTo(new Point(eq.X + 5, eq.Y), true, false);
                        ctx.LineTo(new Point(eq.X, eq.Y + 5), true, false);
                        ctx.LineTo(new Point(eq.X - 5, eq.Y), true, false);
                        ctx.LineTo(new Point(eq.X, eq.Y - 5), true, false);
                    }
                    gear.Freeze();
                    dc.DrawGeometry(null, new Pen(Brushes.White, 1), gear);

                    visual.HitGeometry = new RectangleGeometry(rect.InflateReturn(6));
                }

                _sceneRoot.Children.Add(visual);
                _equipmentVisuals[eq.Id] = visual;
            }
        }

        private void DrawSensors()
        {
            if (_viewModel == null) return;

            foreach (var sensor in _viewModel.Sensors)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Sensor, sensor.Id, sensor);
                using (var dc = visual.RenderOpen())
                {
                    var basePoint = new Point(sensor.X, sensor.Y);
                    var tri = new PointCollection
                    {
                        new Point(basePoint.X, basePoint.Y - 10),
                        new Point(basePoint.X - 8, basePoint.Y + 6),
                        new Point(basePoint.X + 8, basePoint.Y + 6)
                    };

                    var brush = sensor.Value > sensor.AlarmThreshold && sensor.AlarmThreshold > 0
                        ? Brushes.Red
                        : Brushes.Orange;
                    var geometry = new StreamGeometry();
                    using (var ctx = geometry.Open())
                    {
                        ctx.BeginFigure(tri[0], true, true);
                        ctx.PolyLineTo(tri.Skip(1).ToArray(), true, true);
                    }
                    geometry.Freeze();
                    dc.DrawGeometry(brush, new Pen(Brushes.Black, 1), geometry);

                    var label = new FormattedText($"{sensor.Type}:{sensor.Value:0.##}{sensor.Units}", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, _typeface, 9, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                    dc.DrawText(label, new Point(basePoint.X + 12, basePoint.Y - 6));

                    visual.HitGeometry = geometry.GetWidenedPathGeometry(new Pen(Brushes.Transparent, 6));
                }

                _sceneRoot.Children.Add(visual);
                _sensorVisuals[sensor.Id] = visual;
            }
        }

        private void DrawDampers(Dictionary<int, Node> nodeMap)
        {
            if (_viewModel == null) return;

            foreach (var damper in _viewModel.Dampers)
            {
                if (!_branchVisuals.TryGetValue(damper.BranchId, out var branchVisual) || branchVisual.Model is not Branch branch)
                    continue;

                if (!nodeMap.TryGetValue(branch.StartNodeId, out var start) || !nodeMap.TryGetValue(branch.EndNodeId, out var end))
                    continue;

                var totalLength = Math.Max(branch.Length, 1);
                var ratio = Math.Clamp(damper.Position / totalLength, 0, 1);
                var p1 = new Point(start.X, start.Y);
                var p2 = new Point(end.X, end.Y);
                var point = (!double.IsNaN(damper.X) && !double.IsNaN(damper.Y))
                    ? new Point(damper.X, damper.Y)
                    : new Point(p1.X + (p2.X - p1.X) * ratio, p1.Y + (p2.Y - p1.Y) * ratio);

                var visual = new GraphElementVisual(GraphEntityKind.Damper, damper.Id, damper);
                using (var dc = visual.RenderOpen())
                {
                    var vector = p2 - p1;
                    if (vector.Length < 1) continue;
                    vector.Normalize();
                    var perpendicular = new Vector(-vector.Y, vector.X);
                    var half = 12.0;
                    var a = point + perpendicular * half;
                    var b = point - perpendicular * half;

                    var pen = new Pen(Brushes.Black, 2);
                    if (damper.FailState == DamperFailState.Closed)
                        pen = new Pen(Brushes.DarkRed, 3);
                    else if (damper.FailState == DamperFailState.Unknown)
                        pen = new Pen(Brushes.Goldenrod, 3)
                        {
                            DashStyle = DashStyles.Dash
                        };

                    dc.DrawLine(pen, a, b);
                    visual.HitGeometry = new RectangleGeometry(new Rect(a, b).InflateReturn(6));
                }

                _sceneRoot.Children.Add(visual);
                _damperVisuals[damper.Id] = visual;
            }
        }

        private void DrawCrosscuts(Dictionary<int, Node> nodeMap)
        {
            if (_viewModel == null) return;

            foreach (var crosscut in _viewModel.Crosscuts)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Crosscut, crosscut.Id, crosscut);
                using (var dc = visual.RenderOpen())
                {
                    var rect = new Rect(crosscut.X - 10, crosscut.Y - 10, 20, 20);
                    dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(120, 180, 180, 220)), new Pen(Brushes.SlateBlue, 2), rect);
                    visual.HitGeometry = new RectangleGeometry(rect.InflateReturn(6));
                }
                _sceneRoot.Children.Add(visual);
            }
        }

        private void DrawAnnotations()
        {
            if (_viewModel == null) return;

            foreach (var annotation in _viewModel.Annotations)
            {
                var visual = new GraphElementVisual(GraphEntityKind.Annotation, annotation.GetHashCode(), annotation);
                using (var dc = visual.RenderOpen())
                {
                    var color = (Color)ColorConverter.ConvertFromString(annotation.Color);
                    var brush = new SolidColorBrush(color);
                    var pen = new Pen(brush, Math.Max(0.5, annotation.StrokeThickness))
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round
                    };

                    switch (annotation.Kind)
                    {
                        case MainWindowViewModel.AnnotationKind.Text:
                            var typeface = new Typeface(new FontFamily(annotation.FontFamily), FontStyles.Normal, annotation.FontWeight, FontStretches.Normal);
                            var formatted = new FormattedText(annotation.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, annotation.FontSize, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                            var origin = new Point(annotation.X, annotation.Y);
                            dc.PushTransform(new RotateTransform(annotation.Rotation, origin.X, origin.Y));
                            dc.DrawText(formatted, origin);
                            dc.Pop();
                            var textRect = new Rect(origin, new Size(formatted.Width, formatted.Height));
                            visual.HitGeometry = new RectangleGeometry(textRect.InflateReturn(6));
                            break;

                        case MainWindowViewModel.AnnotationKind.Rectangle:
                            var rect = new Rect(annotation.X, annotation.Y, annotation.Width, annotation.Height);
                            var center = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                            var fill = new SolidColorBrush(Color.FromArgb(30, color.R, color.G, color.B));
                            dc.PushTransform(new RotateTransform(annotation.Rotation, center.X, center.Y));
                            dc.DrawRectangle(fill, pen, rect);
                            dc.Pop();
                            visual.HitGeometry = new RectangleGeometry(rect.InflateReturn(4));
                            break;

                        case MainWindowViewModel.AnnotationKind.Arrow:
                        case MainWindowViewModel.AnnotationKind.Line:
                            if (annotation.Points.Count >= 2)
                            {
                                var a = annotation.Points[0];
                                var b = annotation.Points[1];
                                dc.DrawLine(pen, a, b);
                                if (annotation.Kind == MainWindowViewModel.AnnotationKind.Arrow)
                                    DrawArrowHead(dc, brush, pen.Thickness, a, b);
                                visual.HitGeometry = new RectangleGeometry(new Rect(a, b).InflateReturn(pen.Thickness + 6));
                            }
                            break;

                        case MainWindowViewModel.AnnotationKind.Polyline:
                            if (annotation.Points.Count >= 2)
                            {
                                var geometry = new StreamGeometry();
                                using (var ctx = geometry.Open())
                                {
                                    ctx.BeginFigure(annotation.Points[0], false, annotation.IsClosed);
                                    ctx.PolyLineTo(annotation.Points.Skip(1).ToList(), true, true);
                                }
                                geometry.Freeze();
                                dc.DrawGeometry(null, pen, geometry);
                                visual.HitGeometry = geometry.GetWidenedPathGeometry(new Pen(Brushes.Transparent, pen.Thickness + 6));
                            }
                            break;
                    }
                }
                _sceneRoot.Children.Add(visual);
                _annotationVisuals[visual.Id] = visual;
            }
        }

        private void DrawArrowHead(DrawingContext dc, Brush brush, double thickness, Point start, Point end)
        {
            var vector = start - end;
            if (vector.Length < 1) return;
            vector.Normalize();
            var perpendicular = new Vector(-vector.Y, vector.X);
            var size = 8 + thickness;
            var a = end + vector * size + perpendicular * (size / 2);
            var b = end + vector * size - perpendicular * (size / 2);
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(end, true, true);
                ctx.LineTo(a, true, false);
                ctx.LineTo(b, true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(brush, null, geometry);
        }

        private void ApplyTransform()
        {
            var transform = new Matrix();
            transform.Scale(_scale, _scale);
            transform.Translate(_offset.X, _offset.Y);
            _sceneRoot.Transform = new MatrixTransform(transform);
            DrawRulers();
        }

        private void DrawRulers()
        {
            double width = ActualWidth;
            double height = ActualHeight;
            using var hdc = _horizontalRuler.RenderOpen();
            using var vdc = _verticalRuler.RenderOpen();

            if (width <= 0 || height <= 0)
                return;

            const double rulerThickness = 28;
            var background = new SolidColorBrush(Color.FromArgb(235, 250, 250, 250));
            var borderPen = new Pen(new SolidColorBrush(Color.FromArgb(120, 150, 150, 150)), 1);

            hdc.DrawRectangle(background, borderPen, new Rect(0, 0, width, rulerThickness));
            vdc.DrawRectangle(background, borderPen, new Rect(0, 0, rulerThickness, height));

            double step = GetRulerStep();
            if (step <= 0) return;

            var majorPen = new Pen(Brushes.DimGray, 1);
            var minorPen = new Pen(new SolidColorBrush(Color.FromArgb(120, 120, 120, 120)), 1);
            var textBrush = Brushes.Black;

            double worldLeft = ScreenToWorld(new Point(rulerThickness, 0)).X;
            double worldRight = ScreenToWorld(new Point(width, 0)).X;
            double worldTop = ScreenToWorld(new Point(0, rulerThickness)).Y;
            double worldBottom = ScreenToWorld(new Point(0, height)).Y;

            double startX = Math.Floor(worldLeft / step) * step;
            double endX = Math.Ceiling(worldRight / step) * step;
            double startY = Math.Floor(worldTop / step) * step;
            double endY = Math.Ceiling(worldBottom / step) * step;

            int minorDivisions = 5;
            double minorStep = step / minorDivisions;

            // Horizontal ruler ticks
            for (double value = startX; value <= endX; value += minorStep)
            {
                var screen = WorldToScreen(new Point(value, 0)).X;
                if (screen < rulerThickness - 1 || screen > width) continue;
                bool isMajor = Math.Abs((value / step) - Math.Round(value / step)) < 1e-6;
                var pen = isMajor ? majorPen : minorPen;
                double tickHeight = isMajor ? rulerThickness : rulerThickness * 0.6;
                hdc.DrawLine(pen, new Point(screen, rulerThickness), new Point(screen, rulerThickness - tickHeight * (isMajor ? 0.75 : 0.4)));

                if (isMajor)
                {
                    var formatted = new FormattedText(
                        value.ToString("0.##"),
                        CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,
                        _typeface,
                        10,
                        textBrush,
                        VisualTreeHelper.GetDpi(this).PixelsPerDip);
                    hdc.DrawText(formatted, new Point(screen + 2, 4));
                }
            }

            // Vertical ruler ticks
            for (double value = startY; value <= endY; value += minorStep)
            {
                var screen = WorldToScreen(new Point(0, value)).Y;
                if (screen < rulerThickness - 1 || screen > height) continue;
                bool isMajor = Math.Abs((value / step) - Math.Round(value / step)) < 1e-6;
                var pen = isMajor ? majorPen : minorPen;
                double tickWidth = isMajor ? rulerThickness : rulerThickness * 0.6;
                vdc.DrawLine(pen, new Point(rulerThickness, screen), new Point(rulerThickness - tickWidth * (isMajor ? 0.75 : 0.4), screen));

                if (isMajor)
                {
                    var formatted = new FormattedText(
                        value.ToString("0.##"),
                        CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,
                        _typeface,
                        10,
                        textBrush,
                        VisualTreeHelper.GetDpi(this).PixelsPerDip);
                    var origin = new Point(4, screen - formatted.Height / 2);
                    vdc.DrawText(formatted, origin);
                }
            }

            // Corner square
            hdc.DrawRectangle(background, borderPen, new Rect(0, 0, rulerThickness, rulerThickness));
        }

        private double GetRulerStep()
        {
            double unitsPerPixel = 1d / Math.Max(_scale, 1e-6);
            double desiredUnits = unitsPerPixel * 80; // aim ~80px between major ticks
            if (double.IsNaN(desiredUnits) || double.IsInfinity(desiredUnits) || desiredUnits <= 0)
                desiredUnits = 1;

            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(desiredUnits)));
            double normalized = desiredUnits / magnitude;
            double step;
            if (normalized < 1.5) step = 1 * magnitude;
            else if (normalized < 3.5) step = 2 * magnitude;
            else if (normalized < 7.5) step = 5 * magnitude;
            else step = 10 * magnitude;
            return step;
        }

        public (Branch? Branch, Point WorldPoint, double Ratio, double Distance) FindClosestBranch(Point world, double maxDistance = 35)
        {
            if (_viewModel == null) return (null, world, 0, double.PositiveInfinity);

            Branch? closestBranch = null;
            Point closestPoint = world;
            double closestRatio = 0;
            double minDistance = double.PositiveInfinity;

            foreach (var branch in _viewModel.Branches)
            {
                var start = _viewModel.GetNode(branch.StartNodeId);
                var end = _viewModel.GetNode(branch.EndNodeId);
                if (start == null || end == null) continue;

                var projected = ProjectOnSegment(world, new Point(start.X, start.Y), new Point(end.X, end.Y), out double ratio);
                var distance = (projected - world).Length;
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestBranch = branch;
                    closestPoint = projected;
                    closestRatio = ratio;
                }
            }

            if (minDistance <= maxDistance)
                return (closestBranch, closestPoint, closestRatio, minDistance);

            return (null, world, 0, minDistance);
        }

        private static Point ProjectOnSegment(Point point, Point a, Point b, out double ratio)
        {
            var ab = b - a;
            var ap = point - a;
            double lenSquared = ab.X * ab.X + ab.Y * ab.Y;
            if (lenSquared <= double.Epsilon)
            {
                ratio = 0;
                return a;
            }

            ratio = ((ap.X * ab.X) + (ap.Y * ab.Y)) / lenSquared;
            ratio = Math.Clamp(ratio, 0, 1);
            return new Point(a.X + ab.X * ratio, a.Y + ab.Y * ratio);
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var position = e.GetPosition(this);
            var world = ScreenToWorld(position);
            var factor = e.Delta > 0 ? 1.1 : 0.9;
            _scale = Math.Clamp(_scale * factor, 0.2, 8.0);
            _offset = new Vector(position.X - world.X * _scale, position.Y - world.Y * _scale);
            ApplyTransform();
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            Focus();
            var position = e.GetPosition(this);
            var world = ScreenToWorld(position);

            if (e.ChangedButton == MouseButton.Middle)
            {
                ClearSelection();
                _isPanning = true;
                _panStart = position;
                CaptureMouse();
                return;
            }

            if (e.ChangedButton == MouseButton.Right)
            {
                _contextWorldPoint = world;
                ContextRequested?.Invoke(this, world);
            }

            if (e.ChangedButton == MouseButton.Left)
            {
                HandleLeftClick(e, position, world);
            }
        }

        private void HandleLeftClick(MouseButtonEventArgs e, Point position, Point world)
        {
            var hit = HitTest(position);
            if (_tool == GraphEditorTool.AnnotationPolyline && e.ClickCount == 2)
            {
                CompletePolylineAnnotation(false);
                return;
            }

            if (e.ClickCount == 2 && hit != null && hit.Kind == GraphEntityKind.Branch)
            {
                EntityDoubleClicked?.Invoke(this, new GraphEntityEventArgs(hit.Kind, hit.Id, hit.Model));
                return;
            }

            switch (_tool)
            {
                case GraphEditorTool.AddNode:
                    _viewModel?.AddNode(world.X, world.Y);
                    RefreshScene();
                    break;

                case GraphEditorTool.ConnectBranch:
                    if (hit != null && hit.Kind == GraphEntityKind.Node)
                        HandleConnectBranch(hit.Id);
                    break;

                case GraphEditorTool.MoveNode:
                    if (hit != null && hit.Kind == GraphEntityKind.Node)
                    {
                        _movingNodeId = hit.Id;
                        _movingNodeWorld = world;
                        CaptureMouse();
                    }
                    break;

                case GraphEditorTool.MeasureDistance:
                case GraphEditorTool.MeasureAngle:
                case GraphEditorTool.MeasureRoute:
                    _toolPoints.Add(world);
                    UpdateToolOverlay();
                    EvaluateMeasurementIfReady();
                    break;

                case GraphEditorTool.AnnotationText:
                    if (_viewModel != null)
                    {
                        var annotation = new MainWindowViewModel.Annotation
                        {
                            Kind = MainWindowViewModel.AnnotationKind.Text,
                            Text = "Аннотация",
                            X = world.X,
                            Y = world.Y
                        };
                        _viewModel.AddAnnotation(annotation);
                        RefreshScene();
                        SetTool(GraphEditorTool.None);
                    }
                    break;

                case GraphEditorTool.AnnotationRectangle:
                    _toolPoints.Clear();
                    _toolPoints.Add(world);
                    _toolPoints.Add(world);
                    _tool = GraphEditorTool.AnnotationRectangle;
                    UpdateToolOverlay();
                    _movingNodeId = -1; // marker for rectangle drag
                    CaptureMouse();
                    break;

                case GraphEditorTool.AnnotationArrow:
                    _toolPoints.Add(world);
                    if (_toolPoints.Count == 2)
                    {
                        AddArrowAnnotation();
                        SetTool(GraphEditorTool.None);
                    }
                    break;

                case GraphEditorTool.AnnotationLine:
                    _toolPoints.Add(world);
                    if (_toolPoints.Count == 2)
                    {
                        AddLineAnnotation();
                        SetTool(GraphEditorTool.None);
                    }
                    break;

                case GraphEditorTool.AnnotationPolyline:
                    _toolPoints.Add(world);
                    UpdateToolOverlay();
                    break;

                default:
                    if (hit != null)
                    {
                        HighlightSelection(hit.Kind, hit.Id);
                        _viewModel?.SelectEntity(hit.Id);
                        EntitySelected?.Invoke(this, new GraphEntityEventArgs(hit.Kind, hit.Id, hit.Model));
                    }
                    else
                    {
                        ClearSelection();
                    }
                    break;
            }
        }

        private void AddArrowAnnotation()
        {
            if (_viewModel == null || _toolPoints.Count < 2) return;
            var annotation = new MainWindowViewModel.Annotation
            {
                Kind = MainWindowViewModel.AnnotationKind.Arrow,
                Points = new List<Point> { _toolPoints[0], _toolPoints[1] },
                StrokeThickness = 2
            };
            _viewModel.AddAnnotation(annotation);
            RefreshScene();
        }

        private void AddLineAnnotation()
        {
            if (_viewModel == null || _toolPoints.Count < 2) return;
            var annotation = new MainWindowViewModel.Annotation
            {
                Kind = MainWindowViewModel.AnnotationKind.Line,
                Points = new List<Point> { _toolPoints[0], _toolPoints[1] },
                StrokeThickness = 2
            };
            _viewModel.AddAnnotation(annotation);
            RefreshScene();
        }

        private void HandleConnectBranch(int nodeId)
        {
            if (_pendingBranchNode == null)
            {
                _pendingBranchNode = nodeId;
                return;
            }

            if (_pendingBranchNode.Value == nodeId)
                return;

            _viewModel?.AddBranchBetween(_pendingBranchNode.Value, nodeId);
            _pendingBranchNode = null;
            RefreshScene();
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            var position = e.GetPosition(this);
            var world = ScreenToWorld(position);
            MouseWorldPositionChanged?.Invoke(this, world);

            if (_isPanning)
            {
                var delta = position - _panStart;
                _panStart = position;
                _offset += (Vector)delta;
                ApplyTransform();
                return;
            }

            if (_movingNodeId.HasValue && _movingNodeId.Value >= 0 && e.LeftButton == MouseButtonState.Pressed)
            {
                _viewModel?.MoveNode(_movingNodeId.Value, world.X, world.Y);
                RefreshScene();
                return;
            }

            if (_movingNodeId == -1 && _tool == GraphEditorTool.AnnotationRectangle && e.LeftButton == MouseButtonState.Pressed && _toolPoints.Count == 2)
            {
                _toolPoints[1] = world;
                UpdateToolOverlay();
                return;
            }

            if (_toolPoints.Count > 0 && (_tool == GraphEditorTool.MeasureDistance || _tool == GraphEditorTool.MeasureAngle || _tool == GraphEditorTool.MeasureRoute || _tool == GraphEditorTool.AnnotationArrow))
                UpdateToolOverlay(world);

            UpdateHover(position);
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle && _isPanning)
            {
                _isPanning = false;
                ReleaseMouseCapture();
            }

            if (e.ChangedButton == MouseButton.Left && _movingNodeId.HasValue)
            {
                _movingNodeId = null;
                ReleaseMouseCapture();

                if (_tool == GraphEditorTool.AnnotationRectangle && _toolPoints.Count == 2)
                {
                    AddRectangleAnnotation();
                    SetTool(GraphEditorTool.None);
                }
            }
        }

        private void AddRectangleAnnotation()
        {
            if (_viewModel == null || _toolPoints.Count < 2) return;
            var start = _toolPoints[0];
            var end = _toolPoints[1];
            var rect = RectExtensions.FromPoints(start, end);
            var annotation = new MainWindowViewModel.Annotation
            {
                Kind = MainWindowViewModel.AnnotationKind.Rectangle,
                X = rect.X,
                Y = rect.Y,
                Width = rect.Width,
                Height = rect.Height
            };
            _viewModel.AddAnnotation(annotation);
            RefreshScene();
        }

        private void UpdateToolOverlay(Point? preview = null)
        {
            using var dc = _toolVisual.RenderOpen();
            if (_toolPoints.Count == 0 && preview == null) return;

            var pen = new Pen(new SolidColorBrush(Color.FromArgb(180, 40, 120, 255)), 1.5)
            {
                DashStyle = DashStyles.Dot
            };

            if (_tool == GraphEditorTool.MeasureDistance && _toolPoints.Count >= 1)
            {
                var a = _toolPoints[0];
                var b = preview ?? (_toolPoints.Count > 1 ? _toolPoints[1] : a);
                dc.DrawLine(pen, WorldToScreen(a), WorldToScreen(b));
            }
            else if (_tool == GraphEditorTool.MeasureAngle && _toolPoints.Count >= 2)
            {
                var p0 = _toolPoints[0];
                var p1 = _toolPoints[1];
                var p2 = preview ?? (_toolPoints.Count > 2 ? _toolPoints[2] : p1);
                dc.DrawLine(pen, WorldToScreen(p0), WorldToScreen(p1));
                dc.DrawLine(pen, WorldToScreen(p1), WorldToScreen(p2));
            }
            else if (_tool == GraphEditorTool.MeasureRoute && _toolPoints.Count >= 1)
            {
                var pts = _toolPoints.Concat(preview != null ? new[] { preview.Value } : Array.Empty<Point>()).ToList();
                for (int i = 1; i < pts.Count; i++)
                    dc.DrawLine(pen, WorldToScreen(pts[i - 1]), WorldToScreen(pts[i]));
            }
            else if (_tool == GraphEditorTool.AnnotationRectangle && _toolPoints.Count == 2)
            {
                var rect = RectExtensions.FromPoints(_toolPoints[0], preview ?? _toolPoints[1]);
                dc.DrawRectangle(null, pen, new Rect(WorldToScreen(rect.TopLeft), WorldToScreen(rect.BottomRight)));
            }
            else if (_tool == GraphEditorTool.AnnotationArrow && _toolPoints.Count == 1)
            {
                var a = _toolPoints[0];
                var b = preview ?? a;
                dc.DrawLine(pen, WorldToScreen(a), WorldToScreen(b));
            }
            else if (_tool == GraphEditorTool.AnnotationLine && _toolPoints.Count == 1)
            {
                var a = _toolPoints[0];
                var b = preview ?? a;
                dc.DrawLine(pen, WorldToScreen(a), WorldToScreen(b));
            }
            else if (_tool == GraphEditorTool.AnnotationPolyline && _toolPoints.Count >= 1)
            {
                var pts = _toolPoints.Concat(preview != null ? new[] { preview.Value } : Array.Empty<Point>()).ToList();
                for (int i = 1; i < pts.Count; i++)
                    dc.DrawLine(pen, WorldToScreen(pts[i - 1]), WorldToScreen(pts[i]));
            }
        }

        private void EvaluateMeasurementIfReady()
        {
            if (_viewModel == null) return;

            if (_tool == GraphEditorTool.MeasureDistance && _toolPoints.Count == 2)
            {
                var dist = (_toolPoints[1] - _toolPoints[0]).Length;
                MeasurementCompleted?.Invoke(this, new MeasurementEventArgs(_tool, _toolPoints.ToList(), dist));
                _toolPoints.Clear();
                UpdateToolOverlay();
            }
            else if (_tool == GraphEditorTool.MeasureAngle && _toolPoints.Count == 3)
            {
                var a = _toolPoints[0];
                var b = _toolPoints[1];
                var c = _toolPoints[2];
                var angle = VectorAngle(a, b, c);
                MeasurementCompleted?.Invoke(this, new MeasurementEventArgs(_tool, _toolPoints.ToList(), angle));
                _toolPoints.Clear();
                UpdateToolOverlay();
            }
            else if (_tool == GraphEditorTool.MeasureRoute && _toolPoints.Count >= 2)
            {
                if (_toolPoints.Count >= 2 && _toolPoints.Count <= 10)
                {
                    var length = 0.0;
                    for (int i = 1; i < _toolPoints.Count; i++)
                        length += (_toolPoints[i] - _toolPoints[i - 1]).Length;
                    MeasurementCompleted?.Invoke(this, new MeasurementEventArgs(_tool, _toolPoints.ToList(), length));
                }
            }
        }

        public void CompleteRouteMeasurement()
        {
            if (_tool != GraphEditorTool.MeasureRoute || _toolPoints.Count < 2) return;
            var length = 0.0;
            for (int i = 1; i < _toolPoints.Count; i++)
                length += (_toolPoints[i] - _toolPoints[i - 1]).Length;
            MeasurementCompleted?.Invoke(this, new MeasurementEventArgs(_tool, _toolPoints.ToList(), length));
            _toolPoints.Clear();
            UpdateToolOverlay();
        }

        public void CompletePolylineAnnotation(bool closeShape)
        {
            if (_tool != GraphEditorTool.AnnotationPolyline || _viewModel == null || _toolPoints.Count < 2)
            {
                _toolPoints.Clear();
                UpdateToolOverlay();
                return;
            }

            var annotation = new MainWindowViewModel.Annotation
            {
                Kind = MainWindowViewModel.AnnotationKind.Polyline,
                Points = new List<Point>(_toolPoints),
                IsClosed = closeShape,
                StrokeThickness = 2
            };
            _viewModel.AddAnnotation(annotation);
            RefreshScene();
            SetTool(GraphEditorTool.None);
        }

        private static double VectorAngle(Point a, Point b, Point c)
        {
            var v1 = a - b;
            var v2 = c - b;
            var angle = Vector.AngleBetween(v1, v2);
            return Math.Abs(angle);
        }

        private void UpdateHover(Point position)
        {
            var hit = HitTest(position);
            if (hit == null)
            {
                ClearHover();
                return;
            }

            if (_hoverId == hit.Id && _hoverKind == hit.Kind)
                return;

            _hoverId = hit.Id;
            _hoverKind = hit.Kind;
            using var dc = _hoverVisual.RenderOpen();
            var geometry = GetHitGeometry(hit);
            if (geometry == null) return;

            var screenGeometry = geometry.GetTransformedCopy(_sceneRoot.Transform?.Value ?? Matrix.Identity);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(120, 30, 144, 255)), 3), screenGeometry);
        }

        private Geometry? GetHitGeometry(GraphElementVisual visual)
        {
            return visual.HitGeometry;
        }

        private void ClearHover()
        {
            _hoverId = null;
            _hoverKind = null;
            using var dc = _hoverVisual.RenderOpen();
        }

        private void HighlightSelection(GraphEntityKind kind, int id)
        {
            _selectedKind = kind;
            _selectedId = id;
            UpdateSelectionVisual();

             if (_viewModel != null)
            {
                if (kind == GraphEntityKind.Annotation && _annotationVisuals.TryGetValue(id, out var annotationVisual) && annotationVisual.Model is MainWindowViewModel.Annotation annotation)
                    _viewModel.SelectedAnnotation = annotation;
                else if (kind != GraphEntityKind.Annotation)
                    _viewModel.SelectedAnnotation = null;
            }
        }

        private void UpdateSelectionVisual()
        {
            using var dc = _selectionVisual.RenderOpen();
            if (_selectedId == null || _selectedKind == null) return;

            GraphElementVisual? visual = null;
            visual = _selectedKind switch
            {
                GraphEntityKind.Branch => _branchVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Node => _nodeVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Fan => _fanVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Equipment => _equipmentVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Sensor => _sensorVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Damper => _damperVisuals.GetValueOrDefault(_selectedId.Value),
                GraphEntityKind.Annotation => _annotationVisuals.GetValueOrDefault(_selectedId.Value),
                _ => null
            };

            if (visual?.HitGeometry == null) return;

            var geometry = visual.HitGeometry.GetTransformedCopy(_sceneRoot.Transform?.Value ?? Matrix.Identity);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(180, 255, 140, 0)), 4), geometry);
        }

        private void ClearSelection()
        {
            _selectedId = null;
            _selectedKind = null;
            UpdateSelectionVisual();
            if (_viewModel != null)
            {
                if (_viewModel.SelectedEntityId != null)
                    _viewModel.SelectedEntityId = null;
                _viewModel.SelectedAnnotation = null;
            }
        }

        private GraphElementVisual? HitTest(Point position)
        {
            GraphElementVisual? result = null;
            VisualTreeHelper.HitTest(this, null, r =>
            {
                if (r.VisualHit is GraphElementVisual v)
                {
                    result = v;
                    return HitTestResultBehavior.Stop;
                }
                return HitTestResultBehavior.Continue;
            }, new PointHitTestParameters(position));
            return result;
        }

        private Point ScreenToWorld(Point point)
        {
            var matrix = _sceneRoot.Transform?.Value ?? Matrix.Identity;
            if (!matrix.HasInverse) return point;
            matrix.Invert();
            return matrix.Transform(point);
        }

        private Point WorldToScreen(Point point)
        {
            var matrix = _sceneRoot.Transform?.Value ?? Matrix.Identity;
            return matrix.Transform(point);
        }
    }

    internal static class RectExtensions
    {
        public static Rect InflateReturn(this Rect rect, double delta)
        {
            rect.Inflate(delta, delta);
            return rect;
        }

        public static Rect InflateReturn(this Rect rect, double dx, double dy)
        {
            rect.Inflate(dx, dy);
            return rect;
        }

        public static Rect FromPoints(Point a, Point b)
        {
            var x = Math.Min(a.X, b.X);
            var y = Math.Min(a.Y, b.Y);
            var width = Math.Abs(a.X - b.X);
            var height = Math.Abs(a.Y - b.Y);
            return new Rect(x, y, width, height);
        }

        public static Geometry GetTransformedCopy(this Geometry geometry, Matrix transform)
        {
            var copy = geometry.Clone();
            copy.Transform = new MatrixTransform(transform);
            copy.Freeze();
            return copy;
        }
    }
}
