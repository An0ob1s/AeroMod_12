using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AeroMod.Domain.Entities;
using AeroMod.UI.ViewModels;

namespace AeroMod.UI.Views
{
    public partial class Graph2DView : UserControl
    {
        private MainWindowViewModel? _currentVm;
        private bool _suppressTreeNotification;
        private Point _lastWorldPoint;
        private string _measurementSummary = string.Empty;
        private MainWindowViewModel.Annotation? _boundAnnotation;
        private bool _isBindingAnnotation;

        public Graph2DView()
        {
            InitializeComponent();
            Loaded += (_, __) => AttachViewport();
            DataContextChanged += (_, __) => AttachViewport();
        }

        private MainWindowViewModel? Vm => DataContext as MainWindowViewModel;

        private void AttachViewport()
        {
            if (Viewport == null) return;

            Viewport.MouseWorldPositionChanged -= OnViewportMouseWorldPositionChanged;
            Viewport.EntitySelected -= OnViewportEntitySelected;
            Viewport.EntityDoubleClicked -= OnViewportEntityDoubleClicked;
            Viewport.MeasurementCompleted -= OnViewportMeasurementCompleted;
            Viewport.ContextRequested -= OnViewportContextRequested;
            Viewport.ToolChanged -= OnViewportToolChanged;

            if (_currentVm != null)
            {
                _currentVm.SelectedEntityChanged -= OnViewModelSelectedEntityChanged;
                _currentVm.PropertyChanged -= OnViewModelPropertyChanged;
                _currentVm.Mines.CollectionChanged -= OnMinesChanged;
            }

            if (_boundAnnotation != null)
            {
                _boundAnnotation.PropertyChanged -= OnAnnotationPropertyChanged;
                _boundAnnotation = null;
            }

            _currentVm = Vm;
            Viewport.ViewModel = _currentVm;

            if (_currentVm != null)
            {
                _currentVm.SelectedEntityChanged += OnViewModelSelectedEntityChanged;
                _currentVm.PropertyChanged += OnViewModelPropertyChanged;
                _currentVm.Mines.CollectionChanged += OnMinesChanged;
            }

            Viewport.MouseWorldPositionChanged += OnViewportMouseWorldPositionChanged;
            Viewport.EntitySelected += OnViewportEntitySelected;
            Viewport.EntityDoubleClicked += OnViewportEntityDoubleClicked;
            Viewport.MeasurementCompleted += OnViewportMeasurementCompleted;
            Viewport.ContextRequested += OnViewportContextRequested;
            Viewport.ToolChanged += OnViewportToolChanged;

            BindAnnotationEditor();
            ExpandTreeAsync();
            UpdateStatus();
        }

        private void OnViewModelSelectedEntityChanged(object? sender, int? id)
        {
            if (id == null || _currentVm == null) return;
            var model = ResolveModelById(id.Value);
            if (model == null) return;

            _suppressTreeNotification = true;
            NavigationTree.Dispatcher.Invoke(() =>
            {
                NavigationTree.UpdateLayout();
                var item = FindTreeViewItem(NavigationTree, model);
                if (item != null)
                {
                    item.IsSelected = true;
                    item.BringIntoView();
                }
            });
            _suppressTreeNotification = false;
        }

        private void NavigationTree_Loaded(object sender, RoutedEventArgs e)
        {
            ExpandTreeAsync();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedAnnotation))
                BindAnnotationEditor();
        }

        private object? ResolveModelById(int id)
        {
            if (Vm == null) return null;

            object? result = Vm.Branches.FirstOrDefault(b => b.Id == id);
            if (result != null) return result;

            result = Vm.Nodes.FirstOrDefault(n => n.Id == id);
            if (result != null) return result;

            result = Vm.Fans.FirstOrDefault(f => f.Id == id);
            if (result != null) return result;

            result = Vm.Equipments.FirstOrDefault(e => e.Id == id);
            if (result != null) return result;

            result = Vm.Sensors.FirstOrDefault(s => s.Id == id);
            if (result != null) return result;

            result = Vm.Dampers.FirstOrDefault(d => d.Id == id);
            if (result != null) return result;

            return Vm.Annotations.FirstOrDefault(a => a.GetHashCode() == id);
        }

        private void OnViewportContextRequested(object? sender, Point point)
        {
            _lastWorldPoint = point;
            UpdateStatus();
        }

        private void ExpandTreeAsync()
        {
            if (NavigationTree == null) return;
            NavigationTree.Dispatcher.InvokeAsync(() =>
            {
                foreach (var item in NavigationTree.Items)
                {
                    if (NavigationTree.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem tvi)
                        ExpandTreeItem(tvi);
                }
            }, DispatcherPriority.Background);
        }

        private void ExpandTreeItem(TreeViewItem item)
        {
            item.IsExpanded = true;
            item.UpdateLayout();
            foreach (var child in item.Items)
            {
                if (item.ItemContainerGenerator.ContainerFromItem(child) is TreeViewItem childItem)
                    ExpandTreeItem(childItem);
            }
        }

        private void OnViewportMeasurementCompleted(object? sender, MeasurementEventArgs e)
        {
            _measurementSummary = e.Tool switch
            {
                GraphEditorTool.MeasureDistance => $"Расстояние: {e.Value:F1} м",
                GraphEditorTool.MeasureAngle => $"Угол: {e.Value:F1}°",
                GraphEditorTool.MeasureRoute => $"Маршрут: {e.Value:F1} м",
                _ => string.Empty
            };
            UpdateStatus();
        }

        private void OnViewportEntityDoubleClicked(object? sender, GraphEntityEventArgs e)
        {
            Vm?.EditCommand.Execute(null);
        }

        private void OnViewportToolChanged(object? sender, GraphEditorTool e) => UpdateStatus();

        private void OnViewportEntitySelected(object? sender, GraphEntityEventArgs e)
        {
            if (_currentVm == null) return;

            if (e.Kind == GraphEntityKind.Annotation && e.Model is MainWindowViewModel.Annotation annotation)
            {
                _currentVm.SelectedAnnotation = annotation;
                return;
            }

            if (e.Id != 0)
                _currentVm.SelectedEntityId = e.Id;

            if (e.Model == null) return;

            _suppressTreeNotification = true;
            NavigationTree.UpdateLayout();
            var item = FindTreeViewItem(NavigationTree, e.Model);
            if (item != null)
            {
                item.IsSelected = true;
                item.BringIntoView();
            }
            _suppressTreeNotification = false;
        }

        private void OnViewportMouseWorldPositionChanged(object? sender, Point point)
        {
            _lastWorldPoint = point;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            var tool = Viewport?.CurrentTool ?? GraphEditorTool.None;
            var coords = $"X={_lastWorldPoint.X:F1} Y={_lastWorldPoint.Y:F1}";
            var toolName = tool switch
            {
                GraphEditorTool.None => "Инструмент: нет",
                GraphEditorTool.AddNode => "Инструмент: добавление узлов",
                GraphEditorTool.ConnectBranch => "Инструмент: соединение узлов",
                GraphEditorTool.MoveNode => "Инструмент: перемещение узла",
                GraphEditorTool.MeasureDistance => "Инструмент: измерение расстояния",
                GraphEditorTool.MeasureAngle => "Инструмент: измерение угла",
                GraphEditorTool.MeasureRoute => "Инструмент: маршрут",
                GraphEditorTool.AnnotationText => "Инструмент: подпись",
                GraphEditorTool.AnnotationRectangle => "Инструмент: прямоугольник",
                GraphEditorTool.AnnotationArrow => "Инструмент: стрелка",
                GraphEditorTool.AnnotationLine => "Инструмент: линия",
                GraphEditorTool.AnnotationPolyline => "Инструмент: полилиния",
                _ => $"Инструмент: {tool}"
            };

            var summary = string.IsNullOrEmpty(_measurementSummary) ? string.Empty : "  " + _measurementSummary;
            StatusText.Text = $"{coords}   {toolName}{summary}";
        }

        private void NavigationTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (_suppressTreeNotification || Vm == null) return;

            var id = ExtractId(e.NewValue);
            if (id == null) return;

            Vm.SelectedAnnotation = null;
            Vm.SelectedEntityId = id;
            SetTool(GraphEditorTool.None);
            Viewport.FocusEntity(id.Value);
        }

        private void OnMinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            ExpandTreeAsync();
        }

        private static int? ExtractId(object? value) => value switch
        {
            Branch b => b.Id,
            Node n => n.Id,
            Fan f => f.Id,
            Equipment eq => eq.Id,
            Sensor s => s.Id,
            Damper d => d.Id,
            Crosscut c => c.Id,
            _ => null
        };

        private static TreeViewItem? FindTreeViewItem(ItemsControl container, object data)
        {
            if (container.ItemContainerGenerator.ContainerFromItem(data) is TreeViewItem direct)
                return direct;

            foreach (var item in container.Items)
            {
                if (container.ItemContainerGenerator.ContainerFromItem(item) is not TreeViewItem child)
                    continue;

                var result = FindTreeViewItem(child, data);
                if (result != null)
                {
                    child.IsExpanded = true;
                    child.UpdateLayout();
                    return result;
                }
            }

            return null;
        }

        private void AddNode_Click(object sender, RoutedEventArgs e)
        {
            Vm?.AddNode(_lastWorldPoint.X, _lastWorldPoint.Y);
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void ConnectBranch_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.ConnectBranch);

        private void AddFan_Click(object sender, RoutedEventArgs e)
        {
            if (Vm == null) return;
            var placement = ResolvePlacementPoint();
            Vm.AddFanAt(placement.Location.X, placement.Location.Y, placement.Branch, placement.Ratio);
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void AddEquipment_Click(object sender, RoutedEventArgs e)
        {
            if (Vm == null) return;
            var placement = ResolvePlacementPoint();
            Vm.AddEquipmentAt(placement.Location.X, placement.Location.Y, placement.Branch, placement.Ratio);
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void AddSensor_Click(object sender, RoutedEventArgs e)
        {
            if (Vm == null) return;
            var placement = ResolvePlacementPoint();
            Vm.AddSensorAt(placement.Location.X, placement.Location.Y, placement.Branch, placement.Ratio);
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void Edit_Click(object sender, RoutedEventArgs e) => Vm?.EditCommand.Execute(null);

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            Vm?.DeleteCommand.Execute(null);
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void MeasureDistance_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MeasureDistance);

        private void MeasureAngle_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MeasureAngle);

        private void CompleteRoute_Click(object sender, RoutedEventArgs e)
        {
            Viewport.CompleteRouteMeasurement();
            UpdateStatus();
        }

        private void AnnotationText_Click(object sender, RoutedEventArgs e)
        {
            if (Vm == null) return;
            Vm.AddAnnotation(new MainWindowViewModel.Annotation
            {
                Kind = MainWindowViewModel.AnnotationKind.Text,
                Text = "Аннотация",
                X = _lastWorldPoint.X,
                Y = _lastWorldPoint.Y
            });
            Viewport.RefreshScene();
            UpdateStatus();
        }

        private void AnnotationRect_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationRectangle);

        private void AnnotationArrow_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationArrow);

        private void AnnotationLine_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationLine);

        private void AnnotationPolyline_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationPolyline);

        private void CompletePolyline_Click(object sender, RoutedEventArgs e)
        {
            Viewport.CompletePolylineAnnotation(false);
            UpdateStatus();
        }

        private void CompletePolygon_Click(object sender, RoutedEventArgs e)
        {
            Viewport.CompletePolylineAnnotation(true);
            UpdateStatus();
        }

        private void Recalc_Click(object sender, RoutedEventArgs e)
        {
            Vm?.RecalculateCommand.Execute(null);
            UpdateStatus();
        }

        private void ToolAddNode_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AddNode);
        private void ToolConnectBranch_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.ConnectBranch);
        private void ToolMoveNode_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MoveNode);
        private void ToolMeasureDistance_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MeasureDistance);
        private void ToolMeasureAngle_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MeasureAngle);
        private void ToolMeasureRoute_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.MeasureRoute);
        private void ToolAnnotationText_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationText);
        private void ToolAnnotationRect_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationRectangle);
        private void ToolAnnotationArrow_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationArrow);
        private void ToolAnnotationLine_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationLine);
        private void ToolAnnotationPolyline_Click(object sender, RoutedEventArgs e) => SetTool(GraphEditorTool.AnnotationPolyline);
        private void ToolCompletePolyline_Click(object sender, RoutedEventArgs e) => CompletePolyline_Click(sender, e);
        private void ToolCompletePolygon_Click(object sender, RoutedEventArgs e) => CompletePolygon_Click(sender, e);

        private void ToolReset_Click(object sender, RoutedEventArgs e)
        {
            _measurementSummary = string.Empty;
            SetTool(GraphEditorTool.None);
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e) => PerformSearch(SearchBox.Text);

        private void SearchClearButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            _measurementSummary = string.Empty;
            if (Vm != null)
            {
                Vm.SelectedEntityId = null;
                Vm.SelectedAnnotation = null;
            }
            UpdateStatus();
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PerformSearch(SearchBox.Text);
                e.Handled = true;
            }
        }

        private void PerformSearch(string? query)
        {
            if (Vm == null) return;
            if (string.IsNullOrWhiteSpace(query)) return;

            string normalized = query.Trim();
            string lower = normalized.ToLowerInvariant();

            object? match = Vm.Branches.FirstOrDefault(b => (!string.IsNullOrEmpty(b.Name) && b.Name.ToLowerInvariant().Contains(lower)) || b.Id.ToString() == normalized);
            match ??= Vm.Nodes.FirstOrDefault(n => n.Id.ToString() == normalized);
            match ??= Vm.Fans.FirstOrDefault(f => (!string.IsNullOrEmpty(f.Name) && f.Name.ToLowerInvariant().Contains(lower)) || f.Id.ToString() == normalized);
            match ??= Vm.Equipments.FirstOrDefault(eq => (!string.IsNullOrEmpty(eq.Name) && eq.Name.ToLowerInvariant().Contains(lower)) || eq.Id.ToString() == normalized);
            match ??= Vm.Sensors.FirstOrDefault(s => (!string.IsNullOrEmpty(s.Tag) && s.Tag.ToLowerInvariant().Contains(lower)) || s.Id.ToString() == normalized);
            match ??= Vm.Dampers.FirstOrDefault(d => d.Id.ToString() == normalized);
            match ??= Vm.Annotations.FirstOrDefault(a => (!string.IsNullOrEmpty(a.Text) && a.Text.ToLowerInvariant().Contains(lower)));

            if (match != null)
            {
                if (match is MainWindowViewModel.Annotation annotation)
                {
                    Vm.SelectedAnnotation = annotation;
                    _measurementSummary = $"Найдено: аннотация";
                }
                else
                {
                    var id = ExtractId(match);
                    if (id != null)
                    {
                        Vm.SelectedAnnotation = null;
                        Vm.SelectedEntityId = id;
                        Viewport.FocusEntity(id.Value);
                        _measurementSummary = $"Найдено: {GetDisplayName(match)}";
                    }
                }
            }
            else
            {
                _measurementSummary = $"Не найдено: {normalized}";
            }

            UpdateStatus();
        }

        private string GetDisplayName(object model) => model switch
        {
            Branch b => string.IsNullOrEmpty(b.Name) ? $"Выработка {b.Id}" : b.Name,
            Node n => $"Узел {n.Id}",
            Fan f => string.IsNullOrEmpty(f.Name) ? $"Вентилятор {f.Id}" : f.Name,
            Equipment eq => string.IsNullOrEmpty(eq.Name) ? $"Оборудование {eq.Id}" : eq.Name,
            Sensor s => string.IsNullOrEmpty(s.Tag) ? $"Датчик {s.Id}" : s.Tag,
            Damper d => $"Перемычка {d.Id}",
            _ => model.ToString() ?? string.Empty
        };

        private void SetTool(GraphEditorTool tool)
        {
            Viewport.SetTool(tool);
            UpdateStatus();
        }

        private (Branch? Branch, Point Location, double Ratio) ResolvePlacementPoint()
        {
            var result = Viewport.FindClosestBranch(_lastWorldPoint);
            if (result.Branch != null && result.Distance <= 40)
                return (result.Branch, result.WorldPoint, result.Ratio);
            return (null, _lastWorldPoint, 0);
        }

        private void BindAnnotationEditor()
        {
            if (_boundAnnotation != null)
                _boundAnnotation.PropertyChanged -= OnAnnotationPropertyChanged;

            _boundAnnotation = Vm?.SelectedAnnotation;
            if (_boundAnnotation != null)
                _boundAnnotation.PropertyChanged += OnAnnotationPropertyChanged;

            AnnotationEditorPanel.DataContext = _boundAnnotation;
            AnnotationEditorPanel.Visibility = _boundAnnotation != null ? Visibility.Visible : Visibility.Collapsed;
            UpdateAnnotationEditorControls();
        }

        private void UpdateAnnotationEditorControls()
        {
            _isBindingAnnotation = true;
            try
            {
                if (_boundAnnotation != null)
                {
                    FontFamilyCombo.SelectedValue = _boundAnnotation.FontFamily;
                    FontSizeCombo.SelectedValue = _boundAnnotation.FontSize;
                    FontWeightCombo.SelectedValue = _boundAnnotation.FontWeight.ToString();
                    ColorCombo.SelectedValue = _boundAnnotation.Color;
                    StrokeSlider.Value = _boundAnnotation.StrokeThickness;
                }
                else
                {
                    FontFamilyCombo.SelectedIndex = -1;
                    FontSizeCombo.SelectedIndex = -1;
                    FontWeightCombo.SelectedIndex = -1;
                    ColorCombo.SelectedIndex = -1;
                }
            }
            finally
            {
                _isBindingAnnotation = false;
            }
        }

        private void OnAnnotationPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isBindingAnnotation) return;
            UpdateAnnotationEditorControls();
            Viewport.RefreshScene();
        }

        private void AnnotationFontFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_boundAnnotation == null || _isBindingAnnotation) return;
            if (FontFamilyCombo.SelectedValue is string family && !string.IsNullOrEmpty(family))
                _boundAnnotation.FontFamily = family;
        }

        private void AnnotationFontSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_boundAnnotation == null || _isBindingAnnotation) return;
            if (FontSizeCombo.SelectedValue is double size)
                _boundAnnotation.FontSize = size;
        }

        private void AnnotationFontWeight_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_boundAnnotation == null || _isBindingAnnotation) return;
            if (FontWeightCombo.SelectedValue is string value && !string.IsNullOrEmpty(value))
            {
                _boundAnnotation.FontWeight = value switch
                {
                    "Bold" => FontWeights.Bold,
                    "SemiBold" => FontWeights.SemiBold,
                    _ => FontWeights.Normal
                };
            }
        }

        private void AnnotationColor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_boundAnnotation == null || _isBindingAnnotation) return;
            if (ColorCombo.SelectedValue is string color && !string.IsNullOrEmpty(color))
                _boundAnnotation.Color = color;
        }

        private void AnnotationStrokeThickness_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_boundAnnotation == null || _isBindingAnnotation) return;
            _boundAnnotation.StrokeThickness = Math.Round(e.NewValue, 2);
        }

    }
}
