using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using AeroMod.Domain.Entities;
using AeroMod.UI.ViewModels.BranchEditor;

namespace AeroMod.UI.Views.BranchEditor
{
    public partial class BranchSchemaView : UserControl
    {
        private readonly Dictionary<FrameworkElement, object> _entityMap = new();
        private Rect _worldBounds;
        private double _scale = 1.0;
        private Point _offset;
        private FrameworkElement? _dragElement;
        private object? _dragEntity;
        private Point _dragStartCanvas;

        public BranchSchemaView()
        {
            InitializeComponent();
            DataContextChanged += BranchSchemaView_DataContextChanged;
        }

        private BranchSchemaViewModel? ViewModel => DataContext as BranchSchemaViewModel;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachToViewModel(null, ViewModel);
            Redraw();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            Redraw();
        }

        private void BranchSchemaView_DataContextChanged(object? sender, DependencyPropertyChangedEventArgs e)
        {
            AttachToViewModel(e.OldValue as BranchSchemaViewModel, e.NewValue as BranchSchemaViewModel);
            Redraw();
        }

        private void AttachToViewModel(BranchSchemaViewModel? oldVm, BranchSchemaViewModel? newVm)
        {
            if (oldVm != null)
                oldVm.SchemaInvalidated -= OnSchemaInvalidated;

            if (newVm != null)
            {
                newVm.SchemaInvalidated += OnSchemaInvalidated;
                newVm.RefreshGeometry();
            }
        }

        private void OnSchemaInvalidated(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(Redraw);
        }

        private void Redraw()
        {
            DrawingCanvas.Children.Clear();
            _entityMap.Clear();

            if (ViewModel == null)
                return;

            CalculateWorldBounds();
            DrawRulers();
            DrawBranch();
            DrawEquipments();
            DrawSensors();
            DrawFans();
            DrawDampers();
            DrawLengthPointer();
            UpdateStatus(null);
        }

        private void CalculateWorldBounds()
        {
            var points = new List<Point>();

            if (ViewModel?.StartNode is Node start)
                points.Add(new Point(start.X, start.Y));
            if (ViewModel?.EndNode is Node end)
                points.Add(new Point(end.X, end.Y));

            if (ViewModel != null)
            {
                points.AddRange(ViewModel.Branch.Equipments.Select(e => new Point(e.X, e.Y)));
                points.AddRange(ViewModel.Branch.Sensors.Select(s => new Point(s.X, s.Y)));
                points.AddRange(ViewModel.Branch.Fans.Select(f => new Point(f.X, f.Y)));
                points.AddRange(ViewModel.Branch.Dampers.Select(GetDamperPoint));
            }

            if (points.Count == 0)
            {
                _worldBounds = new Rect(new Point(0, 0), new Size(10, 10));
                _scale = 1.0;
                _offset = new Point(20, 20);
                return;
            }

            double minX = points.Min(p => p.X);
            double maxX = points.Max(p => p.X);
            double minY = points.Min(p => p.Y);
            double maxY = points.Max(p => p.Y);

            if (Math.Abs(maxX - minX) < double.Epsilon)
                maxX = minX + 1;
            if (Math.Abs(maxY - minY) < double.Epsilon)
                maxY = minY + 1;

            _worldBounds = new Rect(new Point(minX, minY), new Point(maxX, maxY));

            double width = Math.Max(DrawingCanvas.ActualWidth - 80, 1);
            double height = Math.Max(DrawingCanvas.ActualHeight - 80, 1);
            _scale = Math.Min(width / _worldBounds.Width, height / _worldBounds.Height);
            if (double.IsInfinity(_scale) || double.IsNaN(_scale))
                _scale = 1.0;

            _offset = new Point(40 - _worldBounds.Left * _scale, 40 - _worldBounds.Top * _scale);
        }

        private void DrawBranch()
        {
            if (ViewModel?.StartNode is not Node start || ViewModel.EndNode is not Node end)
                return;

            var startCanvas = WorldToCanvas(new Point(start.X, start.Y));
            var endCanvas = WorldToCanvas(new Point(end.X, end.Y));

            var branchLine = new Line
            {
                X1 = startCanvas.X,
                Y1 = startCanvas.Y,
                X2 = endCanvas.X,
                Y2 = endCanvas.Y,
                Stroke = new SolidColorBrush(Color.FromRgb(48, 87, 135)),
                StrokeThickness = 4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            DrawingCanvas.Children.Add(branchLine);

            DrawNode(startCanvas, start.Id, true);
            DrawNode(endCanvas, end.Id, false);
        }

        private void DrawNode(Point position, int id, bool isStart)
        {
            var ellipse = new Ellipse
            {
                Width = 16,
                Height = 16,
                Fill = isStart ? Brushes.SeaGreen : Brushes.SteelBlue,
                Stroke = Brushes.White,
                StrokeThickness = 2
            };
            Canvas.SetLeft(ellipse, position.X - 8);
            Canvas.SetTop(ellipse, position.Y - 8);
            DrawingCanvas.Children.Add(ellipse);

            var label = new TextBlock
            {
                Text = id.ToString(),
                Foreground = Brushes.Black,
                FontWeight = FontWeights.SemiBold
            };
            Canvas.SetLeft(label, position.X + 10);
            Canvas.SetTop(label, position.Y - 10);
            DrawingCanvas.Children.Add(label);
        }

        private void DrawEquipments()
        {
            if (ViewModel == null)
                return;

            foreach (var equipment in ViewModel.Branch.Equipments)
            {
                var position = WorldToCanvas(new Point(equipment.X, equipment.Y));
                var rect = new Rectangle
                {
                    Width = 18,
                    Height = 18,
                    Fill = new SolidColorBrush(Color.FromRgb(57, 132, 57)),
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5,
                    Cursor = Cursors.Hand,
                    Tag = equipment
                };
                Canvas.SetLeft(rect, position.X - 9);
                Canvas.SetTop(rect, position.Y - 9);
                rect.ToolTip = string.IsNullOrWhiteSpace(equipment.Name) ? "Оборудование" : equipment.Name;
                rect.PreviewMouseLeftButtonDown += Entity_MouseLeftButtonDown;
                rect.MouseMove += Entity_MouseMove;
                rect.MouseLeftButtonUp += Entity_MouseLeftButtonUp;
                DrawingCanvas.Children.Add(rect);
                _entityMap[rect] = equipment;
            }
        }

        private void DrawSensors()
        {
            if (ViewModel == null)
                return;

            foreach (var sensor in ViewModel.Branch.Sensors)
            {
                var position = WorldToCanvas(new Point(sensor.X, sensor.Y));
                var polygon = new Polygon
                {
                    Points = new PointCollection
                    {
                        new Point(position.X, position.Y - 12),
                        new Point(position.X - 10, position.Y + 8),
                        new Point(position.X + 10, position.Y + 8)
                    },
                    Fill = new SolidColorBrush(Color.FromRgb(230, 140, 30)),
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5,
                    Cursor = Cursors.Hand,
                    Tag = sensor
                };
                polygon.ToolTip = string.IsNullOrWhiteSpace(sensor.Tag) ? "Датчик" : sensor.Tag;
                polygon.PreviewMouseLeftButtonDown += Entity_MouseLeftButtonDown;
                polygon.MouseMove += Entity_MouseMove;
                polygon.MouseLeftButtonUp += Entity_MouseLeftButtonUp;
                DrawingCanvas.Children.Add(polygon);
                _entityMap[polygon] = sensor;
            }
        }

        private void DrawFans()
        {
            if (ViewModel == null)
                return;

            foreach (var fan in ViewModel.Branch.Fans)
            {
                var position = WorldToCanvas(new Point(fan.X, fan.Y));
                var ellipse = new Ellipse
                {
                    Width = 22,
                    Height = 22,
                    Fill = new SolidColorBrush(Color.FromRgb(99, 62, 170)),
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5,
                    Cursor = Cursors.Hand,
                    Tag = fan
                };
                Canvas.SetLeft(ellipse, position.X - 11);
                Canvas.SetTop(ellipse, position.Y - 11);
                ellipse.ToolTip = string.IsNullOrWhiteSpace(fan.Name) ? "Вентилятор" : fan.Name;
                ellipse.PreviewMouseLeftButtonDown += Entity_MouseLeftButtonDown;
                ellipse.MouseMove += Entity_MouseMove;
                ellipse.MouseLeftButtonUp += Entity_MouseLeftButtonUp;
                DrawingCanvas.Children.Add(ellipse);
                _entityMap[ellipse] = fan;
            }
        }

        private void DrawDampers()
        {
            if (ViewModel == null)
                return;

            foreach (var damper in ViewModel.Branch.Dampers)
            {
                var position = WorldToCanvas(GetDamperPoint(damper));
                var line = new Rectangle
                {
                    Width = 4,
                    Height = 24,
                    Fill = new SolidColorBrush(Color.FromRgb(200, 70, 70)),
                    Stroke = Brushes.White,
                    StrokeThickness = 1,
                    RenderTransform = new RotateTransform(45, 2, 12),
                    Cursor = Cursors.Hand,
                    Tag = damper
                };
                Canvas.SetLeft(line, position.X - 2);
                Canvas.SetTop(line, position.Y - 12);
                line.ToolTip = "Перемычка";
                line.PreviewMouseLeftButtonDown += Entity_MouseLeftButtonDown;
                line.MouseMove += Entity_MouseMove;
                line.MouseLeftButtonUp += Entity_MouseLeftButtonUp;
                DrawingCanvas.Children.Add(line);
                _entityMap[line] = damper;
            }
        }

        private void DrawLengthPointer()
        {
            if (ViewModel?.StartNode is not Node start || ViewModel.EndNode is not Node end)
                return;

            var startCanvas = WorldToCanvas(new Point(start.X, start.Y));
            var endCanvas = WorldToCanvas(new Point(end.X, end.Y));

            var y = DrawingCanvas.ActualHeight - 28;
            var lengthLine = new Line
            {
                X1 = Math.Min(startCanvas.X, endCanvas.X),
                X2 = Math.Max(startCanvas.X, endCanvas.X),
                Y1 = y,
                Y2 = y,
                Stroke = Brushes.Gray,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };
            DrawingCanvas.Children.Add(lengthLine);

            var text = new TextBlock
            {
                Text = $"L = {ViewModel.BranchLength:0.##} м",
                Foreground = Brushes.DimGray,
                FontWeight = FontWeights.SemiBold
            };
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var textWidth = text.DesiredSize.Width;
            Canvas.SetLeft(text, (DrawingCanvas.ActualWidth - textWidth) / 2);
            Canvas.SetTop(text, y - 24);
            DrawingCanvas.Children.Add(text);
        }

        private void DrawRulers()
        {
            DrawHorizontalRuler();
            DrawVerticalRuler();
        }

        private void DrawHorizontalRuler()
        {
            HorizontalRuler.Children.Clear();

            var background = new Rectangle
            {
                Fill = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                Width = HorizontalRuler.ActualWidth,
                Height = HorizontalRuler.ActualHeight
            };
            HorizontalRuler.Children.Add(background);

            var scale = GetNiceScale(_worldBounds.Width);
            for (double value = Math.Floor(_worldBounds.Left / scale) * scale;
                 value <= _worldBounds.Right;
                 value += scale)
            {
                var x = WorldToCanvas(new Point(value, _worldBounds.Top)).X;
                var tick = new Line
                {
                    X1 = x,
                    X2 = x,
                    Y1 = HorizontalRuler.ActualHeight,
                    Y2 = HorizontalRuler.ActualHeight - 12,
                    Stroke = Brushes.Gray,
                    StrokeThickness = 1
                };
                HorizontalRuler.Children.Add(tick);

                var label = new TextBlock
                {
                    Text = value.ToString("0.##"),
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(label, x + 2);
                Canvas.SetTop(label, 2);
                HorizontalRuler.Children.Add(label);
            }
        }

        private void DrawVerticalRuler()
        {
            VerticalRuler.Children.Clear();

            var background = new Rectangle
            {
                Fill = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                Width = VerticalRuler.ActualWidth,
                Height = VerticalRuler.ActualHeight
            };
            VerticalRuler.Children.Add(background);

            var scale = GetNiceScale(_worldBounds.Height);
            for (double value = Math.Floor(_worldBounds.Top / scale) * scale;
                 value <= _worldBounds.Bottom;
                 value += scale)
            {
                var y = WorldToCanvas(new Point(_worldBounds.Left, value)).Y;
                var tick = new Line
                {
                    X1 = VerticalRuler.ActualWidth,
                    X2 = VerticalRuler.ActualWidth - 12,
                    Y1 = y,
                    Y2 = y,
                    Stroke = Brushes.Gray,
                    StrokeThickness = 1
                };
                VerticalRuler.Children.Add(tick);

                var label = new TextBlock
                {
                    Text = value.ToString("0.##"),
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(label, 4);
                Canvas.SetTop(label, y - 10);
                VerticalRuler.Children.Add(label);
            }
        }

        private static double GetNiceScale(double range)
        {
            if (range <= 0)
                return 1;

            var raw = range / 10;
            var power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            var normalized = raw / power;

            double step = normalized switch
            {
                < 1.5 => 1,
                < 3.5 => 2,
                < 7.5 => 5,
                _ => 10
            };

            return step * power;
        }

        private void Entity_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && _entityMap.TryGetValue(element, out var entity))
            {
                _dragElement = element;
                _dragEntity = entity;
                _dragStartCanvas = e.GetPosition(DrawingCanvas);
                element.CaptureMouse();
            }
        }

        private void Entity_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragElement == null || _dragEntity == null || ViewModel == null)
            {
                UpdateStatus(e.GetPosition(DrawingCanvas));
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                ReleaseDrag();
                return;
            }

            var canvasPoint = e.GetPosition(DrawingCanvas);
            var worldPoint = CanvasToWorld(canvasPoint);
            ViewModel.UpdateEntityPosition(_dragEntity, worldPoint.X, worldPoint.Y);
        }

        private void Entity_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            ReleaseDrag();
        }

        private void ReleaseDrag()
        {
            _dragElement?.ReleaseMouseCapture();
            _dragElement = null;
            _dragEntity = null;
        }

        private void DrawingCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (ViewModel == null)
                return;

            var position = e.GetPosition(DrawingCanvas);
            var world = CanvasToWorld(position);

            var context = new ContextMenu();
            var element = e.OriginalSource as FrameworkElement;
            object? entity = element != null && _entityMap.ContainsKey(element) ? _entityMap[element] : null;

            void AddMenuItem(string header, Action action)
            {
                var item = new MenuItem { Header = header };
                item.Click += (_, __) => action();
                context.Items.Add(item);
            }

            AddMenuItem("Добавить оборудование", () => ViewModel.AddEquipment(world));
            AddMenuItem("Добавить датчик", () => ViewModel.AddSensor(world));
            AddMenuItem("Добавить вентилятор", () => ViewModel.AddFan(world));
            AddMenuItem("Добавить перемычку", () => ViewModel.AddDamper(world));

            if (entity != null)
            {
                context.Items.Add(new Separator());
                AddMenuItem("Удалить элемент", () => ViewModel.RemoveEntity(entity));
            }

            context.IsOpen = true;
        }

        private void DrawingCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            UpdateStatus(e.GetPosition(DrawingCanvas));
        }

        private void UpdateStatus(Point? canvasPoint)
        {
            if (ViewModel == null)
                return;

            string cursor = canvasPoint.HasValue
                ? FormatPoint(CanvasToWorld(canvasPoint.Value))
                : "-";

            StatusText.Text = $"Длина: {ViewModel.BranchLength:0.##} м | Уклон: {ViewModel.BranchSlope:0.##}° | Курсор: {cursor}";
        }

        private static string FormatPoint(Point p) => $"X={p.X:0.##} м; Y={p.Y:0.##} м";

        private Point WorldToCanvas(Point world)
        {
            return new Point(world.X * _scale + _offset.X, world.Y * _scale + _offset.Y);
        }

        private Point CanvasToWorld(Point canvas)
        {
            return new Point((canvas.X - _offset.X) / _scale, (canvas.Y - _offset.Y) / _scale);
        }

        private Point GetDamperPoint(Damper damper)
        {
            if (!double.IsNaN(damper.X) && !double.IsNaN(damper.Y))
                return new Point(damper.X, damper.Y);

            if (ViewModel?.StartNode is not Node start || ViewModel.EndNode is not Node end)
                return new Point(0, 0);

            var ratio = ViewModel.BranchLength > double.Epsilon ? damper.Position / ViewModel.BranchLength : 0.5;
            ratio = Math.Clamp(ratio, 0, 1);
            return new Point(start.X + (end.X - start.X) * ratio, start.Y + (end.Y - start.Y) * ratio);
        }

        private void DrawingCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            ReleaseDrag();
        }

        private void DrawingCanvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (Equals(e.Source, DrawingCanvas))
            {
                ReleaseDrag();
            }
        }

    }
}
