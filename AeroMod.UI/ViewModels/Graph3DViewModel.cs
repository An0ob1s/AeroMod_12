using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Models.Visualization;
using AeroMod.Domain.Services;
using AeroMod.UI.Services;

namespace AeroMod.UI.ViewModels
{
    public class Graph3DViewModel : BaseViewModel, IDisposable
    {
        private readonly MainWindowViewModel _mainViewModel;
        private readonly VisualizationService _visualizationService;
        private readonly Scene3DBuilder _sceneBuilder;
        private readonly List<INotifyCollectionChanged> _subscriptions = new();

        private Scene3DModel? _scene;
        private Model3DGroup? _sceneRoot;
        private PerspectiveCamera? _camera;
        private bool _flightMode;
        private double _cameraSpeed = 60;
        private VisualizationColorMode _colorMode;
        private ScenarioMode _scenarioMode = ScenarioMode.Normal;

        private bool _showNodes = true;
        private bool _showBranches = true;
        private bool _showFans = true;
        private bool _showSensors = true;
        private bool _showEquipments = true;
        private bool _showDampers = true;
        private bool _showCrosscuts = true;
        private bool _showPersons = true;

        private bool _showAirflow = true;
        private bool _showPressure = true;
        private bool _showTemperature = true;
        private bool _showGas = true;
        private bool _showHumidity = true;

        private GeometryModel3D? _highlightedModel;
        private EmissiveMaterial? _highlightMaterial;
        private SceneElementInfo? _selectedElement;

        private readonly Dictionary<(SceneElementType Type, int Id), GeometryModel3D> _elementIndex = new();

        public Graph3DViewModel(MainWindowViewModel mainViewModel, VisualizationService visualizationService, Scene3DBuilder sceneBuilder)
        {
            _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));
            _visualizationService = visualizationService ?? throw new ArgumentNullException(nameof(visualizationService));
            _sceneBuilder = sceneBuilder ?? throw new ArgumentNullException(nameof(sceneBuilder));

            _colorMode = _mainViewModel.Mode;

            _mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
            _mainViewModel.SelectedEntityChanged += OnMainSelectionChanged;

            Subscribe(_mainViewModel.Mines);
            Subscribe(_mainViewModel.Plasts);
            Subscribe(_mainViewModel.Branches);
            Subscribe(_mainViewModel.Nodes);
            Subscribe(_mainViewModel.Fans);
            Subscribe(_mainViewModel.Dampers);
            Subscribe(_mainViewModel.Equipments);
            Subscribe(_mainViewModel.Sensors);
            Subscribe(_mainViewModel.Persons);
            Subscribe(_mainViewModel.Crosscuts);

            RefreshScene();
        }

        public Model3DGroup? SceneRoot
        {
            get => _sceneRoot;
            private set => Set(ref _sceneRoot, value);
        }

        public PerspectiveCamera? Camera
        {
            get => _camera;
            private set => Set(ref _camera, value);
        }

        public Scene3DModel? Scene => _scene;

        public VisualizationColorMode ColorMode
        {
            get => _colorMode;
            set
            {
                if (!Set(ref _colorMode, value))
                    return;

                if (_mainViewModel.Mode != value)
                    _mainViewModel.Mode = value;
                else
                    RefreshScene();
            }
        }

        public ScenarioMode ScenarioMode
        {
            get => _scenarioMode;
            set
            {
                if (Set(ref _scenarioMode, value))
                    RefreshScene();
            }
        }

        public bool FlightMode
        {
            get => _flightMode;
            set => Set(ref _flightMode, value);
        }

        public double CameraSpeed
        {
            get => _cameraSpeed;
            set => Set(ref _cameraSpeed, Math.Clamp(value, 5, 500));
        }

        public bool ShowNodes { get => _showNodes; set { if (Set(ref _showNodes, value)) RefreshScene(); } }
        public bool ShowBranches { get => _showBranches; set { if (Set(ref _showBranches, value)) RefreshScene(); } }
        public bool ShowFans { get => _showFans; set { if (Set(ref _showFans, value)) RefreshScene(); } }
        public bool ShowSensors { get => _showSensors; set { if (Set(ref _showSensors, value)) RefreshScene(); } }
        public bool ShowEquipments { get => _showEquipments; set { if (Set(ref _showEquipments, value)) RefreshScene(); } }
        public bool ShowDampers { get => _showDampers; set { if (Set(ref _showDampers, value)) RefreshScene(); } }
        public bool ShowCrosscuts { get => _showCrosscuts; set { if (Set(ref _showCrosscuts, value)) RefreshScene(); } }
        public bool ShowPersons { get => _showPersons; set { if (Set(ref _showPersons, value)) RefreshScene(); } }

        public bool ShowAirflow { get => _showAirflow; set { if (Set(ref _showAirflow, value)) RefreshScene(); } }
        public bool ShowPressureLayer { get => _showPressure; set { if (Set(ref _showPressure, value)) RefreshScene(); } }
        public bool ShowTemperatureLayer { get => _showTemperature; set { if (Set(ref _showTemperature, value)) RefreshScene(); } }
        public bool ShowGasLayer { get => _showGas; set { if (Set(ref _showGas, value)) RefreshScene(); } }
        public bool ShowHumidityLayer { get => _showHumidity; set { if (Set(ref _showHumidity, value)) RefreshScene(); } }

        public SceneElementInfo? SelectedElement
        {
            get => _selectedElement;
            private set => Set(ref _selectedElement, value);
        }

        public IReadOnlyList<BillboardLabel3D> Labels => _scene?.Labels ?? Array.Empty<BillboardLabel3D>();

        public void RefreshScene()
        {
            var context = new SceneBuildContext
            {
                Mines = _mainViewModel.Mines.ToList(),
                Plasts = _mainViewModel.Plasts.ToList(),
                Branches = _mainViewModel.Branches.ToList(),
                Nodes = _mainViewModel.Nodes.ToList(),
                Fans = _mainViewModel.Fans.ToList(),
                Dampers = _mainViewModel.Dampers.ToList(),
                Equipments = _mainViewModel.Equipments.ToList(),
                Sensors = _mainViewModel.Sensors.ToList(),
                Persons = _mainViewModel.Persons.ToList(),
                Crosscuts = _mainViewModel.Crosscuts.ToList()
            };

            var options = new SceneBuildOptions
            {
                ColorMode = ColorMode,
                Scenario = ScenarioMode,
                ShowNodes = ShowNodes,
                ShowBranches = ShowBranches,
                ShowFans = ShowFans,
                ShowSensors = ShowSensors,
                ShowEquipments = ShowEquipments,
                ShowDampers = ShowDampers,
                ShowCrosscuts = ShowCrosscuts,
                ShowPersons = ShowPersons,
                ShowAirflow = ShowAirflow,
                ShowPressureLayer = ShowPressureLayer,
                ShowTemperatureLayer = ShowTemperatureLayer,
                ShowGasLayer = ShowGasLayer,
                ShowHumidityLayer = ShowHumidityLayer,
                SelectedEntityId = _mainViewModel.SelectedEntityId,
                BranchSamplingStep = 40
            };

            var snapshot = _visualizationService.Build(context, options);
            _scene = _sceneBuilder.Build(snapshot, ColorMode);
            SceneRoot = _scene.Root;
            RebuildIndex();

            if (Camera == null)
                Camera = _sceneBuilder.BuildDefaultCamera(_scene);

            SelectedElement = null;
            HighlightModel(null, Colors.Transparent);

            OnPropertyChanged(nameof(Labels));

            if (_mainViewModel.SelectedEntityId.HasValue)
                HighlightEntity(_mainViewModel.SelectedEntityId.Value);
        }

        public void ResetCamera()
        {
            if (_scene == null) return;
            Camera = _sceneBuilder.BuildDefaultCamera(_scene);
        }

        public bool TrySelectModel(Model3D? model)
        {
            if (model is GeometryModel3D geometry && _scene != null && _scene.Metadata.TryGetValue(model, out var info))
            {
                SelectedElement = info;
                HighlightModel(geometry, info.BaseColor);
                _mainViewModel.SelectEntity(info.Id);
                return true;
            }
            return false;
        }

        public void HighlightEntity(int id)
        {
            if (_scene == null)
                return;

            var match = _elementIndex.FirstOrDefault(pair => pair.Key.Id == id);
            if (match.Value != null && _scene.Metadata.TryGetValue(match.Value, out var info))
            {
                SelectedElement = info;
                HighlightModel(match.Value, info.BaseColor);
            }
        }

        private void RebuildIndex()
        {
            _elementIndex.Clear();
            if (_scene == null)
                return;

            foreach (var pair in _scene.Metadata)
            {
                if (pair.Key is GeometryModel3D geometry)
                    _elementIndex[(pair.Value.Type, pair.Value.Id)] = geometry;
            }
        }

        private void HighlightModel(GeometryModel3D? model, Color color)
        {
            if (_highlightedModel != null && _highlightMaterial != null)
            {
                if (_highlightedModel.Material is MaterialGroup previousGroup)
                    previousGroup.Children.Remove(_highlightMaterial);
                if (_highlightedModel.BackMaterial is MaterialGroup previousBackGroup)
                    previousBackGroup.Children.Remove(_highlightMaterial);
            }

            _highlightedModel = null;
            _highlightMaterial = null;

            if (model == null)
                return;

            if (model.Material is not MaterialGroup group)
                return;

            var brush = new SolidColorBrush(Color.FromArgb(200, color.R, color.G, color.B));
            var emissive = new EmissiveMaterial(brush);
            group.Children.Add(emissive);
            if (model.BackMaterial is MaterialGroup backGroup)
                backGroup.Children.Add(emissive);

            _highlightedModel = model;
            _highlightMaterial = emissive;
        }

        private void Subscribe(INotifyCollectionChanged collection)
        {
            collection.CollectionChanged += OnCollectionChanged;
            _subscriptions.Add(collection);
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RefreshScene();
        }

        private void OnMainViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.Mode))
            {
                if (_colorMode != _mainViewModel.Mode)
                {
                    _colorMode = _mainViewModel.Mode;
                    OnPropertyChanged(nameof(ColorMode));
                    RefreshScene();
                }
            }
        }

        private void OnMainSelectionChanged(object? sender, int? id)
        {
            if (!id.HasValue) return;
            HighlightEntity(id.Value);
        }

        public void Dispose()
        {
            _mainViewModel.PropertyChanged -= OnMainViewModelPropertyChanged;
            _mainViewModel.SelectedEntityChanged -= OnMainSelectionChanged;

            foreach (var sub in _subscriptions)
                sub.CollectionChanged -= OnCollectionChanged;

            HighlightModel(null, Colors.Transparent);
        }
    }
}
