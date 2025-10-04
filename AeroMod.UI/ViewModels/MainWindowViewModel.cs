using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Models.Visualization;
using AeroMod.Domain.Services;
using AeroMod.Domain.Infrastructure;
using AeroMod.Domain.Services.Calculation;
using AeroMod.UI.Commands;
using AeroMod.UI.DTO;
using AeroMod.UI.Services;
using AeroMod.UI.ViewModels.Entities;
using AeroMod.UI.ViewModels.Editors;
using AeroMod.UI.Windows;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AeroMod.UI.ViewModels
{
    /// <summary>
    /// Главная VM приложения.
    /// </summary>
    public partial class MainWindowViewModel : BaseViewModel
    {
        private readonly IBranchMetricsService _branchMetricsService;

        // ==================== ВЫБОР МОДЕЛИ ====================
        private Mine? _selectedMine;
        public Mine? SelectedMine
        {
            get => _selectedMine;
            set => Set(ref _selectedMine, value);
        }
        private Plast? _selectedPlast;
        public Plast? SelectedPlast
        {
            get => _selectedPlast;
            set => Set(ref _selectedPlast, value);
        }
        public bool ShowColumnSensorId { get; set; } = true;
        public bool ShowColumnSensorTag { get; set; } = true;
        public bool ShowColumnSensorType { get; set; } = true;
        public bool ShowColumnSensorValue { get; set; } = true;
        public bool ShowColumnSensorThreshold { get; set; } = true;
        public bool ShowColumnSensorUnits { get; set; } = true;
        public bool ShowColumnSensorStatus { get; set; } = true;

           // Видимость колонок в таблице "Выработки"
        public bool ShowColumnPersonId { get; set; } = true;
        public bool ShowColumnPersonName { get; set; } = true;
        public bool ShowColumnPersonSpeed { get; set; } = true;
        public bool ShowColumnPersonStrength { get; set; } = true;
        public bool ShowColumnPersonRole { get; set; } = true;
        // ----------------- Branches Columns -----------------
        private bool _showColumnLength = true;
public bool ShowColumnLength { get => _showColumnLength; set => Set(ref _showColumnLength, value); }

private bool _showColumnCrossSection = true;
public bool ShowColumnCrossSection { get => _showColumnCrossSection; set => Set(ref _showColumnCrossSection, value); }

private bool _showColumnPerimeter = true;
public bool ShowColumnPerimeter { get => _showColumnPerimeter; set => Set(ref _showColumnPerimeter, value); }

private bool _showColumnResistance = true;
public bool ShowColumnResistance { get => _showColumnResistance; set => Set(ref _showColumnResistance, value); }

private bool _showColumnVelocity = true;
public bool ShowColumnVelocity { get => _showColumnVelocity; set => Set(ref _showColumnVelocity, value); }

private bool _showColumnMethane = true;
public bool ShowColumnMethane { get => _showColumnMethane; set => Set(ref _showColumnMethane, value); }

private bool _showColumnCO2 = true;
public bool ShowColumnCO2 { get => _showColumnCO2; set => Set(ref _showColumnCO2, value); }

private bool _showColumnOxygen = true;
public bool ShowColumnOxygen { get => _showColumnOxygen; set => Set(ref _showColumnOxygen, value); }
        // ----- Fans table -----
        private bool _showColumnFanName = true;
        public bool ShowColumnFanName { get => _showColumnFanName; set => Set(ref _showColumnFanName, value); }

        private bool _showColumnFanPower = true;
        public bool ShowColumnFanPower { get => _showColumnFanPower; set => Set(ref _showColumnFanPower, value); }

        private bool _showColumnFanCapacity = true;
        public bool ShowColumnFanCapacity { get => _showColumnFanCapacity; set => Set(ref _showColumnFanCapacity, value); }

        private bool _showColumnFanPressure = true;
        public bool ShowColumnFanPressure { get => _showColumnFanPressure; set => Set(ref _showColumnFanPressure, value); }

        private bool _showColumnFanEfficiency = true;
        public bool ShowColumnFanEfficiency { get => _showColumnFanEfficiency; set => Set(ref _showColumnFanEfficiency, value); }

        // ----- Nodes table -----
        private bool _showColumnNodeX = true;
        public bool ShowColumnNodeX { get => _showColumnNodeX; set => Set(ref _showColumnNodeX, value); }

        private bool _showColumnNodeY = true;
        public bool ShowColumnNodeY { get => _showColumnNodeY; set => Set(ref _showColumnNodeY, value); }

        private bool _showColumnNodeZ = true;
        public bool ShowColumnNodeZ { get => _showColumnNodeZ; set => Set(ref _showColumnNodeZ, value); }

        private bool _showColumnNodeType = true;
        public bool ShowColumnNodeType { get => _showColumnNodeType; set => Set(ref _showColumnNodeType, value); }

        private bool _showColumnNodeVelocity = true;
        public bool ShowColumnNodeVelocity
        {
            get => _showColumnNodeVelocity;
            set => Set(ref _showColumnNodeVelocity, value);
        }



        // ==================== КОЛЛЕКЦИИ DOMAIN ====================
        public ObservableCollection<Mine> Mines { get; } = new();
        public ObservableCollection<Plast> Plasts { get; } = new();
        public ObservableCollection<Branch> Branches { get; } = new();
        public ObservableCollection<Node> Nodes { get; } = new();
        public ObservableCollection<Fan> Fans { get; } = new();
        public ObservableCollection<Damper> Dampers { get; } = new();
        public ObservableCollection<Equipment> Equipments { get; } = new();
        public ObservableCollection<Sensor> Sensors { get; } = new();
        public ObservableCollection<Person> Persons { get; } = new();
        public ObservableCollection<Crosscut> Crosscuts { get; } = new();

        // ==================== КОЛЛЕКЦИИ VM ====================
        public ObservableCollection<BranchViewModel> BranchesVm { get; } = new();
        public ObservableCollection<NodeViewModel> NodesVm { get; } = new();
        public ObservableCollection<FanViewModel> FansVm { get; } = new();
        public ObservableCollection<DamperViewModel> DampersVm { get; } = new();
        public ObservableCollection<EquipmentViewModel> EquipmentsVm { get; } = new();
        public ObservableCollection<SensorViewModel> SensorsVm { get; } = new();
        public ObservableCollection<PersonViewModel> PersonsVm { get; } = new();
        public ObservableCollection<CrosscutViewModel> CrosscutsVm { get; } = new();

        // ==================== ЖУРНАЛ ====================
        public ObservableCollection<string> EventLog { get; } = new();
        private void Log(string message) => EventLog.Add($"{DateTime.Now:T}: {message}");

        // ==================== СОСТОЯНИЕ/НАСТРОЙКИ ====================
        private readonly SerializationService _serializer;
        private readonly CalculationFacade _calculationFacade;
        private readonly DomainDataService _dataService;
        private readonly VisualizationService _visualizationService;
        private readonly Scene3DBuilder _scene3DBuilder;
        private string? _currentFilePath;
        public string? CurrentFilePath { get => _currentFilePath; set => Set(ref _currentFilePath, value); }

        private bool _isDirty;
        public bool IsDirty { get => _isDirty; set => Set(ref _isDirty, value); }

        private int _selectedTabIndex;
        public int SelectedTabIndex { get => _selectedTabIndex; set => Set(ref _selectedTabIndex, value); }

        private VisualizationColorMode _mode = VisualizationColorMode.Default;
        public VisualizationColorMode Mode { get => _mode; set => Set(ref _mode, value); }

        private bool _showLog = true;
        public bool ShowLog { get => _showLog; set => Set(ref _showLog, value); }

        private Graph3DWindow? _graph3DWindow;

        // Фильтры
        private bool _filterActiveBranches;
        public bool FilterActiveBranches { get => _filterActiveBranches; set => Set(ref _filterActiveBranches, value); }

        private bool _filterCritical;
        public bool FilterCritical { get => _filterCritical; set => Set(ref _filterCritical, value); }

        private bool _showCriticalOnly;
        public bool ShowCriticalOnly { get => _showCriticalOnly; set => Set(ref _showCriticalOnly, value); }

        // Слои 2D-схемы
        private bool _layerNodes = true;
        public bool LayerNodes { get => _layerNodes; set => Set(ref _layerNodes, value); }

        private bool _layerBranches = true;
        public bool LayerBranches { get => _layerBranches; set => Set(ref _layerBranches, value); }

        private bool _layerFans = true;
        public bool LayerFans { get => _layerFans; set => Set(ref _layerFans, value); }

        private bool _layerEquipments = true;
        public bool LayerEquipments { get => _layerEquipments; set => Set(ref _layerEquipments, value); }

        private bool _layerDampers = true;
        public bool LayerDampers { get => _layerDampers; set => Set(ref _layerDampers, value); }

        private bool _layerSensors = true;
        public bool LayerSensors { get => _layerSensors; set => Set(ref _layerSensors, value); }

        private bool _layerAnnotations = true;
        public bool LayerAnnotations { get => _layerAnnotations; set => Set(ref _layerAnnotations, value); }

        private bool _layerCrosscuts = true;
        public bool LayerCrosscuts { get => _layerCrosscuts; set => Set(ref _layerCrosscuts, value); }

        // Управление видимостью таблиц
        private bool _showBranchesTable = true;
        public bool ShowBranchesTable { get => _showBranchesTable; set => Set(ref _showBranchesTable, value); }

        private bool _showNodesTable = true;
        public bool ShowNodesTable { get => _showNodesTable; set => Set(ref _showNodesTable, value); }

        private bool _showFansTable = true;
        public bool ShowFansTable { get => _showFansTable; set => Set(ref _showFansTable, value); }

        // Выбор объекта на схеме
        private int? _selectedEntityId;
        public int? SelectedEntityId
        {
            get => _selectedEntityId;
            set
            {
                if (Set(ref _selectedEntityId, value))
                    SelectedEntityChanged?.Invoke(this, value);
            }
        }
        public event EventHandler<int?>? SelectedEntityChanged;
        public void SelectEntity(int id) => SelectedEntityId = id;

        // Масштаб
        private double _scale = 1.0;
        public double Scale { get => _scale; set => Set(ref _scale, value); }

        // Аннотации
        public ObservableCollection<Annotation> Annotations { get; set; } = new();
        public enum AnnotationKind
        {
            Text,
            Rectangle,
            Arrow,
            Line,
            Polyline
        }

        public class Annotation : BaseViewModel
        {
            private AnnotationKind _kind = AnnotationKind.Text;
            public AnnotationKind Kind { get => _kind; set => Set(ref _kind, value); }

            private string _text = string.Empty;
            public string Text { get => _text; set => Set(ref _text, value); }

            private double _x;
            public double X { get => _x; set => Set(ref _x, value); }

            private double _y;
            public double Y { get => _y; set => Set(ref _y, value); }

            private double _width = 60;
            public double Width { get => _width; set => Set(ref _width, value); }

            private double _height = 20;
            public double Height { get => _height; set => Set(ref _height, value); }

            private double _rotation;
            public double Rotation { get => _rotation; set => Set(ref _rotation, value); }

            private string _color = "#FF333333";
            public string Color { get => _color; set => Set(ref _color, value); }

            private List<Point> _points = new();
            public List<Point> Points { get => _points; set => Set(ref _points, value); }

            private string _fontFamily = "Segoe UI";
            public string FontFamily { get => _fontFamily; set => Set(ref _fontFamily, value); }

            private double _fontSize = 12;
            public double FontSize { get => _fontSize; set => Set(ref _fontSize, value); }

            private FontWeight _fontWeight = FontWeights.Normal;
            public FontWeight FontWeight { get => _fontWeight; set => Set(ref _fontWeight, value); }

            private double _strokeThickness = 2;
            public double StrokeThickness { get => _strokeThickness; set => Set(ref _strokeThickness, value); }

            private bool _isClosed;
            public bool IsClosed { get => _isClosed; set => Set(ref _isClosed, value); }
        }

        public Annotation? SelectedAnnotation
        {
            get => _selectedAnnotation;
            set => Set(ref _selectedAnnotation, value);
        }

        private Annotation? _selectedAnnotation;

        public Annotation AddAnnotation(Annotation annotation)
        {
            if (annotation == null) throw new ArgumentNullException(nameof(annotation));
            Annotations.Add(annotation);
            SelectedAnnotation = annotation;
            IsDirty = true;
            return annotation;
        }

        public void RemoveAnnotation(Annotation annotation)
        {
            if (annotation == null) return;
            Annotations.Remove(annotation);
            if (SelectedAnnotation == annotation)
                SelectedAnnotation = null;
            IsDirty = true;
        }

        // ==================== КОМАНДЫ ====================
        public ICommand SaveCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand NewModelCommand { get; }
        public ICommand ImportCommand { get; }
        public ICommand DictionariesCommand { get; }
        public ICommand OpcConfigCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand AddNodeCommand { get; }
        public ICommand AddBranchCommand { get; }
        public ICommand EditBranchCommand { get; }
        public ICommand DeleteBranchCommand { get; }
        public ICommand AddFanCommand { get; }
        public ICommand EditFanCommand { get; }
        public ICommand DeleteFanCommand { get; }
        public ICommand AddDamperCommand { get; }
        public ICommand EditDamperCommand { get; }
        public ICommand DeleteDamperCommand { get; }
        public ICommand AddEquipmentCommand { get; }
        public ICommand EditEquipmentCommand { get; }
        public ICommand DeleteEquipmentCommand { get; }
        public ICommand AddPersonCommand { get; }
        public ICommand EditPersonCommand { get; }
        public ICommand DeletePersonCommand { get; }
        public ICommand AddSensorCommand { get; }
        public ICommand EditSensorCommand { get; }
        public ICommand DeleteSensorCommand { get; }
        public ICommand EditNodeCommand { get; }
        public ICommand DeleteNodeCommand { get; }
        public ICommand FindBranchCommand { get; }
        public ICommand FindNodeCommand { get; }
        public ICommand Zoom100Command { get; }
        public ICommand Zoom125Command { get; }
        public ICommand Zoom150Command { get; }
        public ICommand ToggleLogCommand { get; }
        public ICommand ColorModeDefaultCommand { get; }
        public ICommand ColorModeSpeedPressureCommand { get; }
        public ICommand ColorModeTemperatureCommand { get; }
        public ICommand ColorModeGasCommand { get; }
        public ICommand CompareScenariosCommand { get; }
        public ICommand ReportsCommand { get; }
        public ICommand AboutCommand { get; }
        public ICommand ManualCommand { get; }
        public ICommand LiteratureCommand { get; }
        public ICommand LicenseCommand { get; }
        public ICommand Show2DCommand { get; }
        public ICommand Show3DCommand { get; }
        public ICommand SettingsCommand { get; }
        public ICommand AirCommand { get; }
        public ICommand WaterCommand { get; }
        public ICommand FireCommand { get; }
        public ICommand EvacCommand { get; }
        public ICommand RunCalcCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand RecalculateCommand { get; }
        public ICommand MeasureDistanceCommand { get; }
        public ICommand MeasureAngleCommand { get; }
        // Выработки — флаги показа колонок
        public bool ShowColumnBranchId { get; set; } = true;
        public bool ShowColumnBranchPlastId { get; set; } = true;
        public bool ShowColumnBranchStartNodeId { get; set; } = true;
        public bool ShowColumnBranchEndNodeId { get; set; } = true;
        public bool ShowColumnBranchName { get; set; } = true;
        public bool ShowColumnBranchLength { get; set; } = true;
        public bool ShowColumnBranchCrossSection { get; set; } = true;
        public bool ShowColumnBranchPerimeter { get; set; } = true;
        public bool ShowColumnBranchSlopeAngle { get; set; } = true;
        public bool ShowColumnBranchSupportType { get; set; } = true;
        public bool ShowColumnBranchCategory { get; set; } = true;
        public bool ShowColumnBranchGeology { get; set; } = true;
        public bool ShowColumnBranchState { get; set; } = true;
        public bool ShowColumnBranchResistanceCalc { get; set; } = true;
        public bool ShowColumnBranchResistanceFact { get; set; } = true;
        public bool ShowColumnBranchAirVelocity { get; set; } = true;
        public bool ShowColumnBranchQFact { get; set; } = true;
        public bool ShowColumnBranchQCalc { get; set; } = true;
        public bool ShowColumnBranchDepression { get; set; } = true;
        public bool ShowColumnBranchIsReverseFlow { get; set; } = true;
        public bool ShowColumnBranchGasEmission { get; set; } = true;
        public bool ShowColumnBranchDegasification { get; set; } = true;
        public bool ShowColumnBranchWaterFlow { get; set; } = true;
        public bool ShowColumnBranchMethanePercent { get; set; } = true;
        public bool ShowColumnBranchCO2Percent { get; set; } = true;
        public bool ShowColumnBranchOxygenPercent { get; set; } = true;
        public bool ShowColumnBranchRoughness { get; set; } = true;
        public bool ShowColumnBranchLeakageCoeff { get; set; } = true;
        public bool ShowColumnBranchDustIndex { get; set; } = true;
        public bool ShowColumnBranchAirTemperature { get; set; } = true;
        public bool ShowColumnBranchHumidity { get; set; } = true;
        public bool ShowColumnBranchLastUpdated { get; set; } = true;
        public bool ShowDampersTable { get; set; } = true;
        public bool ShowColumnDamperId { get; set; } = true;
        public bool ShowColumnDamperType { get; set; } = true;
        public bool ShowColumnDamperState { get; set; } = true;
        public bool ShowColumnDamperOpening { get; set; } = true;
        public bool ShowColumnNodeId { get; set; } = true;
        public bool ShowColumnFanId { get; set; } = true;
        public bool ShowColumnFanState { get; set; } = true;

        // ==================== КОНСТРУКТОР ====================
        public MainWindowViewModel()
            : this(
                new SerializationService(),
                new CalculationFacade(
                    new NetworkSolverWithActives(new LossConfigService(AppContext.BaseDirectory)),
                    new GasService()),
                new DomainDataService(),
                new VisualizationService(),
                new Scene3DBuilder(),
                new BranchMetricsService())
        {
        }
        public MainWindowViewModel(
            SerializationService serializer,
            CalculationFacade calculationFacade,
            DomainDataService dataService,
            VisualizationService visualizationService,
            Scene3DBuilder scene3DBuilder,
            IBranchMetricsService branchMetricsService)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _calculationFacade = calculationFacade ?? throw new ArgumentNullException(nameof(calculationFacade));
            _dataService = dataService ?? throw new ArgumentNullException(nameof(dataService));
            _visualizationService = visualizationService ?? throw new ArgumentNullException(nameof(visualizationService));
            _scene3DBuilder = scene3DBuilder ?? throw new ArgumentNullException(nameof(scene3DBuilder));
            _branchMetricsService = branchMetricsService ?? throw new ArgumentNullException(nameof(branchMetricsService));

            // Файл
            SaveCommand = new AsyncRelayCommand(_ => SaveModelAsync());
            OpenCommand = new AsyncRelayCommand(_ => OpenModelAsync());
            NewModelCommand = new RelayCommand(_ => NewModel());
            ImportCommand = new RelayCommand(_ => Stub("Импорт модели"));
            DictionariesCommand = new RelayCommand(_ => Stub("Открыт редактор справочников"));
            OpcConfigCommand = new RelayCommand(_ => Stub("Открыта настройка OPC сервера"));
            ExitCommand = new RelayCommand(_ => Application.Current.Shutdown());

            // Добавление
            AddNodeCommand = new RelayCommand(_ => AddNodeInteractive());
            EditNodeCommand = new RelayCommand(EditNode);
            DeleteNodeCommand = new RelayCommand(DeleteNode);
            AddBranchCommand = new RelayCommand(_ => AddBranch());
            EditBranchCommand = new RelayCommand(_ => EditBranch());
            DeleteBranchCommand = new RelayCommand(_ => DeleteBranch());
            AddFanCommand = new RelayCommand(_ => AddFan());
            EditFanCommand = new RelayCommand(_ => EditFan());
            DeleteFanCommand = new RelayCommand(_ => DeleteFan());
            AddDamperCommand = new RelayCommand(_ => AddDamper());
            EditDamperCommand = new RelayCommand(_ => EditDamper());
            DeleteDamperCommand = new RelayCommand(_ => DeleteDamper());
            AddEquipmentCommand = new RelayCommand(_ => AddEquipment());
            EditEquipmentCommand = new RelayCommand(_ => EditEquipment());
            DeleteEquipmentCommand = new RelayCommand(_ => DeleteEquipment());
            AddPersonCommand = new RelayCommand(_ => AddPerson());
            EditPersonCommand = new RelayCommand(_ => EditPerson());
            DeletePersonCommand = new RelayCommand(_ => DeletePerson());
            AddSensorCommand = new RelayCommand(_ => AddSensor());
            EditSensorCommand = new RelayCommand(_ => EditSensor());
            DeleteSensorCommand = new RelayCommand(_ => DeleteSensor());

            // Поиск
            FindBranchCommand = new RelayCommand(_ => Stub("Поиск выработки"));
            FindNodeCommand = new RelayCommand(_ => Stub("Поиск узла"));

            // Вид/масштаб
            Zoom100Command = new RelayCommand(_ => Scale = 1.0);
            Zoom125Command = new RelayCommand(_ => Scale = 1.25);
            Zoom150Command = new RelayCommand(_ => Scale = 1.5);
            ToggleLogCommand = new RelayCommand(_ => ShowLog = !ShowLog);

            // Режимы окраски
            ColorModeDefaultCommand = new RelayCommand(_ => Mode = VisualizationColorMode.Default);
            ColorModeSpeedPressureCommand = new RelayCommand(_ => Mode = VisualizationColorMode.Pressure);
            ColorModeTemperatureCommand = new RelayCommand(_ => Mode = VisualizationColorMode.Temperature);
            ColorModeGasCommand = new RelayCommand(_ => Mode = VisualizationColorMode.Gas);

            // Сервисные
            CompareScenariosCommand = new RelayCommand(_ => Stub("Сравнение сценариев"));
            ReportsCommand = new RelayCommand(_ => Stub("Формирование отчётов"));
            AboutCommand = new RelayCommand(_ => Stub("О программе"));
            ManualCommand = new RelayCommand(_ => Stub("Инструкция"));
            LiteratureCommand = new RelayCommand(_ => Stub("Литература"));
            LicenseCommand = new RelayCommand(_ => Stub("Лицензия"));

            // Верхняя панель кнопок
            Show2DCommand = new RelayCommand(_ =>
            {
                var win = new AeroMod.UI.Windows.Graph2DWindow { DataContext = this };
                Stub("Открыт вид 2D");
                win.Show();
            });
            Show3DCommand = new RelayCommand(_ => Open3DView());
            SettingsCommand = new RelayCommand(_ => Stub("Открыты настройки"));
            AirCommand = new RelayCommand(_ => Stub("Режим: Воздух"));
            WaterCommand = new RelayCommand(_ => Stub("Режим: Вода"));
            FireCommand = new RelayCommand(_ => Stub("Режим: Пожар"));
            EvacCommand = new RelayCommand(_ => Stub("Режим: Эвакуация"));

            // Расчёт
            RunCalcCommand = new AsyncRelayCommand(_ => RunCalculationAsync());
            RecalculateCommand = new AsyncRelayCommand(_ => RunCalculationAsync());

            // Редактирование/удаление
            EditCommand = new RelayCommand(_ => EditSelected());
            DeleteCommand = new RelayCommand(_ => DeleteSelected());

            // Измерения
            MeasureDistanceCommand = new RelayCommand(_ => StartMeasureDistance());
            MeasureAngleCommand = new RelayCommand(_ => StartMeasureAngle());
        }

        // ==================== МЕТОДЫ ====================
        private void Open3DView()
        {
            if (_graph3DWindow != null && _graph3DWindow.IsVisible)
            {
                _graph3DWindow.Focus();
                return;
            }

            var viewModel = new Graph3DViewModel(this, _visualizationService, _scene3DBuilder);
            var window = new Graph3DWindow(viewModel)
            {
                Owner = Application.Current.MainWindow
            };
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_graph3DWindow, window))
                    _graph3DWindow = null;
            };
            _graph3DWindow = window;
            window.Show();
            Log("Открыт 3D вид");
        }

        private void Stub(string message) => Log(message);

        public void NewModel()
        {
            Mines.Clear();
            Plasts.Clear();
            Branches.Clear();
            Nodes.Clear();
            Fans.Clear();
            Dampers.Clear();
            Equipments.Clear();
            Sensors.Clear();
            Persons.Clear();
            Crosscuts.Clear();

            _dataService.LoadDemo(Mines, Plasts, Branches, Nodes, Fans, Dampers, Equipments, Sensors, Persons, Crosscuts);

            SyncViewModels();

            EnsureDefaultMineAndPlast();
            Log("Создан новый проект ");
            IsDirty = true;
            CurrentFilePath = null;
        }

        private void AddNodeInteractive()
        {
            var node = _dataService.CreateNode();
            if (ShowNodeEditor(node))
            {
                RegisterNode(node);
                SelectedNodeVm = NodesVm.FirstOrDefault(n => n.Id == node.Id);
            }
        }

        public Node AddNode()
        {
            var node = _dataService.CreateNode();
            RegisterNode(node);
            return node;
        }

        public Node AddNode(double x, double y)
        {
            var node = _dataService.CreateNode(x, y);
            RegisterNode(node);
            return node;
        }

        private void RegisterNode(Node node)
        {
            Nodes.Add(node);
            SyncViewModels();
            Log($"Добавлен новый узел с Id={node.Id}");
            IsDirty = true;
        }

        private BranchViewModel? _selectedBranchVm;
        public BranchViewModel? SelectedBranchVm
        {
            get => _selectedBranchVm;
            set => Set(ref _selectedBranchVm, value);
        }

        private NodeViewModel? _selectedNodeVm;
        public NodeViewModel? SelectedNodeVm
        {
            get => _selectedNodeVm;
            set => Set(ref _selectedNodeVm, value);
        }

        private FanViewModel? _selectedFanVm;
        public FanViewModel? SelectedFanVm
        {
            get => _selectedFanVm;
            set => Set(ref _selectedFanVm, value);
        }

        private DamperViewModel? _selectedDamperVm;
        public DamperViewModel? SelectedDamperVm
        {
            get => _selectedDamperVm;
            set => Set(ref _selectedDamperVm, value);
        }

        private EquipmentViewModel? _selectedEquipmentVm;
        public EquipmentViewModel? SelectedEquipmentVm
        {
            get => _selectedEquipmentVm;
            set => Set(ref _selectedEquipmentVm, value);
        }

        private PersonViewModel? _selectedPersonVm;
        public PersonViewModel? SelectedPersonVm
        {
            get => _selectedPersonVm;
            set => Set(ref _selectedPersonVm, value);
        }

        private SensorViewModel? _selectedSensorVm;
        public SensorViewModel? SelectedSensorVm
        {
            get => _selectedSensorVm;
            set => Set(ref _selectedSensorVm, value);
        }

        public void AddBranch()
        {
            var branch = _dataService.CreateBranch(Nodes.ToList(), Branches.Select(b => b.Id));
            var wnd = new BranchEditorWindow(branch, this) { Owner = Application.Current.MainWindow };
            if (wnd.ShowDialog() == true)
            {
                Branches.Add(branch);
                AttachBranchToFirstPlast(branch);
                SyncViewModels();
            }
        }
        public void EditBranch()
        {
            if (SelectedBranchVm?.Id is int id)
            {
                var branch = Branches.FirstOrDefault(b => b.Id == id);
                if (branch != null)
                {
                var wnd = new BranchEditorWindow(branch, this) { Owner = Application.Current.MainWindow };
                    wnd.ShowDialog();
                SyncViewModels();
                }
            }
        }

        public Branch? AddBranchBetween(int startNodeId, int endNodeId, string? name = null)
        {
            if (startNodeId == 0 || endNodeId == 0 || startNodeId == endNodeId)
                return null;

            var branch = _dataService.CreateBranch(startNodeId, endNodeId, Branches.Select(b => b.Id));
            if (!string.IsNullOrWhiteSpace(name))
                branch.Name = name!;

            branch.PlastId = Plasts.FirstOrDefault()?.Id ?? branch.PlastId;
            Branches.Add(branch);
            AttachBranchToFirstPlast(branch);
            SyncViewModels();
            Log($"Добавлена выработка Id={branch.Id} между узлами {startNodeId}-{endNodeId}");
            IsDirty = true;
            return branch;
        }

        public void MoveNode(int nodeId, double x, double y)
        {
            var node = Nodes.FirstOrDefault(n => n.Id == nodeId);
            if (node == null) return;
            _dataService.UpdateNodePosition(node, x, y);
            SyncViewModels();
            IsDirty = true;
        }

        public Node? GetNode(int nodeId) => Nodes.FirstOrDefault(n => n.Id == nodeId);
        public Branch? GetBranch(int branchId) => Branches.FirstOrDefault(b => b.Id == branchId);
        public Fan? GetFan(int fanId) => Fans.FirstOrDefault(f => f.Id == fanId);
        public Equipment? GetEquipment(int eqId) => Equipments.FirstOrDefault(e => e.Id == eqId);
        public Sensor? GetSensor(int sensorId) => Sensors.FirstOrDefault(s => s.Id == sensorId);
        public Damper? GetDamper(int damperId) => Dampers.FirstOrDefault(d => d.Id == damperId);

        private void AttachBranchToFirstPlast(Branch branch)
        {
            var plast = Plasts.FirstOrDefault();
            if (plast == null) return;
            if (!plast.Branches.Contains(branch))
                plast.Branches.Add(branch);
        }

        public void DeleteBranch()
        {
            if (SelectedBranchVm?.Id is int id)
            {
                var branch = Branches.FirstOrDefault(b => b.Id == id);
                if (branch != null)
                {
                    Branches.Remove(branch);
                    SyncViewModels();
                }
            }
        }

        private void EditNode(object? parameter)
        {
            if (TryEditHierarchyItem(parameter))
                return;

            EditSelectedNode();
        }

        private void EditSelectedNode()
        {
            var vm = SelectedNodeVm;
            if (vm == null) return;
            var node = vm.Domain;
            if (ShowNodeEditor(node))
            {
                SyncViewModels();
                SelectedNodeVm = NodesVm.FirstOrDefault(n => n.Id == node.Id);
                IsDirty = true;
            }
        }

        private void DeleteNode(object? parameter)
        {
            if (TryDeleteHierarchyItem(parameter))
                return;

            DeleteSelectedNode();
        }

        private void DeleteSelectedNode()
        {
            if (SelectedNodeVm == null) return;
            Nodes.Remove(SelectedNodeVm.Domain);
            SyncViewModels();
            SelectedNodeVm = null;
            IsDirty = true;
        }

        private void EditFan()
        {
            var vm = SelectedFanVm;
            if (vm == null) return;
            var fan = vm.Domain;
            if (ShowFanEditor(fan))
            {
                SyncViewModels();
                SelectedFanVm = FansVm.FirstOrDefault(f => f.Id == fan.Id);
                IsDirty = true;
            }
        }

        private void DeleteFan()
        {
            if (SelectedFanVm == null) return;
            var fan = SelectedFanVm.Domain;
            var branch = fan.BranchId.HasValue ? Branches.FirstOrDefault(b => b.Id == fan.BranchId.Value) : null;
            branch?.Fans.Remove(fan);
            Fans.Remove(fan);
            SyncViewModels();
            SelectedFanVm = null;
            IsDirty = true;
        }

        private void EditDamper()
        {
            var vm = SelectedDamperVm;
            if (vm == null) return;
            var damper = vm.Domain;
            if (ShowDamperEditor(damper))
            {
                SyncViewModels();
                SelectedDamperVm = DampersVm.FirstOrDefault(d => d.Id == damper.Id);
                IsDirty = true;
            }
        }

        private void DeleteDamper()
        {
            if (SelectedDamperVm == null) return;
            var damper = SelectedDamperVm.Domain;
            var branch = Branches.FirstOrDefault(b => b.Id == damper.BranchId);
            branch?.Dampers.Remove(damper);
            Dampers.Remove(damper);
            SyncViewModels();
            SelectedDamperVm = null;
            IsDirty = true;
        }

        private void EditEquipment()
        {
            var vm = SelectedEquipmentVm;
            if (vm == null) return;
            var equipment = vm.Domain;
            if (ShowEquipmentEditor(equipment))
            {
                SyncViewModels();
                SelectedEquipmentVm = EquipmentsVm.FirstOrDefault(e => e.Id == equipment.Id);
                IsDirty = true;
            }
        }

        private void DeleteEquipment()
        {
            if (SelectedEquipmentVm == null) return;
            var equipment = SelectedEquipmentVm.Domain;
            var branch = Branches.FirstOrDefault(b => b.Id == equipment.BranchId);
            branch?.Equipments.Remove(equipment);
            Equipments.Remove(equipment);
            SyncViewModels();
            SelectedEquipmentVm = null;
            IsDirty = true;
        }

        private void EditPerson()
        {
            var vm = SelectedPersonVm;
            if (vm == null) return;
            var person = vm.Domain;
            if (ShowPersonEditor(person))
            {
                SyncViewModels();
                SelectedPersonVm = PersonsVm.FirstOrDefault(p => p.Id == person.Id);
                IsDirty = true;
            }
        }

        private void DeletePerson()
        {
            if (SelectedPersonVm == null) return;
            var person = SelectedPersonVm.Domain;
            var branch = Branches.FirstOrDefault(b => b.Id == person.BranchId);
            branch?.Persons.Remove(person);
            Persons.Remove(person);
            SyncViewModels();
            SelectedPersonVm = null;
            IsDirty = true;
        }

        private void EditSensor()
        {
            var vm = SelectedSensorVm;
            if (vm == null) return;
            var sensor = vm.Domain;
            if (ShowSensorEditor(sensor))
            {
                SyncViewModels();
                SelectedSensorVm = SensorsVm.FirstOrDefault(s => s.Id == sensor.Id);
                IsDirty = true;
            }
        }

        private void DeleteSensor()
        {
            if (SelectedSensorVm == null) return;
            var sensor = SelectedSensorVm.Domain;
            var branch = Branches.FirstOrDefault(b => b.Id == sensor.BranchId);
            branch?.Sensors.Remove(sensor);
            Sensors.Remove(sensor);
            SyncViewModels();
            SelectedSensorVm = null;
            IsDirty = true;
        }
        public void AddFan()
        {
            var fan = _dataService.CreateFan();
            if (ShowFanEditor(fan))
            {
                RegisterFan(fan);
                SelectedFanVm = FansVm.FirstOrDefault(f => f.Id == fan.Id);
            }
        }

        public Fan AddFan(double x, double y)
        {
            var fan = _dataService.CreateFan();
            RegisterFan(fan, null, x, y, 0);
            return fan;
        }

        public Fan AddFanAt(double x, double y, Branch? branch, double ratio)
        {
            var fan = _dataService.CreateFan();
            RegisterFan(fan, branch, x, y, ratio);
            return fan;
        }

        public void AddEquipment()
        {
            var eq = _dataService.CreateEquipment();
            if (ShowEquipmentEditor(eq))
            {
                RegisterEquipment(eq);
                SelectedEquipmentVm = EquipmentsVm.FirstOrDefault(e => e.Id == eq.Id);
            }
        }

        public Equipment AddEquipment(double x, double y)
        {
            var eq = _dataService.CreateEquipment();
            RegisterEquipment(eq, null, x, y, 0);
            return eq;
        }

        public Equipment AddEquipmentAt(double x, double y, Branch? branch, double ratio)
        {
            var eq = _dataService.CreateEquipment();
            RegisterEquipment(eq, branch, x, y, ratio);
            return eq;
        }

        public void AddDamper()
        {
            var damper = _dataService.CreateDamper();
            if (ShowDamperEditor(damper))
            {
                RegisterDamper(damper);
                SelectedDamperVm = DampersVm.FirstOrDefault(d => d.Id == damper.Id);
            }
        }

        public void AddPerson()
        {
            var person = _dataService.CreatePerson();
            if (ShowPersonEditor(person))
            {
                RegisterPerson(person);
                SelectedPersonVm = PersonsVm.FirstOrDefault(p => p.Id == person.Id);
            }
        }

        public void AddSensor()
        {
            var sensor = _dataService.CreateSensor();
            if (ShowSensorEditor(sensor))
            {
                RegisterSensor(sensor);
                SelectedSensorVm = SensorsVm.FirstOrDefault(s => s.Id == sensor.Id);
            }
        }

        public Sensor AddSensor(double x, double y)
        {
            var sensor = _dataService.CreateSensor();
            RegisterSensor(sensor, null, x, y, 0);
            return sensor;
        }

        public Sensor AddSensorAt(double x, double y, Branch? branch, double ratio)
        {
            var sensor = _dataService.CreateSensor();
            RegisterSensor(sensor, branch, x, y, ratio);
            return sensor;
        }

        private bool ShowNodeEditor(Node node)
        {
            var vm = new NodeEditorViewModel(node);
            var window = new NodeEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private bool ShowFanEditor(Fan fan)
        {
            var vm = new FanEditorViewModel(fan, Branches);
            var window = new FanEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private bool ShowDamperEditor(Damper damper)
        {
            var vm = new DamperEditorViewModel(damper);
            var window = new DamperEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private bool ShowEquipmentEditor(Equipment equipment)
        {
            var vm = new EquipmentEditorViewModel(equipment);
            var window = new EquipmentEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private bool ShowPersonEditor(Person person)
        {
            var vm = new PersonEditorViewModel(person);
            var window = new PersonEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private bool ShowSensorEditor(Sensor sensor)
        {
            var vm = new SensorEditorViewModel(sensor);
            var window = new SensorEditorWindow(vm)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private void RegisterFan(Fan fan, Branch? branch, double x, double y, double ratio)
        {
            fan.X = x;
            fan.Y = y;
            if (branch != null)
            {
                fan.BranchId = branch.Id;
                fan.Pressure = fan.Pressure == 0 ? 800 : fan.Pressure;
                if (!branch.Fans.Contains(fan))
                    branch.Fans.Add(fan);
            }

            Fans.Add(fan);
            SyncViewModels();
            Log($"Добавлен вентилятор Id={fan.Id}");
            IsDirty = true;
        }

        private void RegisterFan(Fan fan)
        {
            Branch? branch = null;
            if (fan.BranchId.HasValue)
                branch = Branches.FirstOrDefault(b => b.Id == fan.BranchId.Value);

            RegisterFan(fan, branch, fan.X, fan.Y, 0);
        }

        private void RegisterEquipment(Equipment eq, Branch? branch, double x, double y, double ratio)
        {
            eq.X = x;
            eq.Y = y;
            if (branch != null)
            {
                eq.BranchId = branch.Id;
                eq.Z = InterpolateZ(branch, ratio);
                eq.Parameters ??= new System.Collections.Generic.Dictionary<string, double>();
                eq.Parameters["BranchRatio"] = ratio;
                if (!branch.Equipments.Contains(eq))
                    branch.Equipments.Add(eq);
            }

            Equipments.Add(eq);
            SyncViewModels();
            Log($"Добавлено оборудование Id={eq.Id}");
            IsDirty = true;
        }

        private void RegisterEquipment(Equipment equipment)
        {
            var branch = Branches.FirstOrDefault(b => b.Id == equipment.BranchId);
            if (branch != null && !branch.Equipments.Contains(equipment))
                branch.Equipments.Add(equipment);

            Equipments.Add(equipment);
            SyncViewModels();
            Log($"Добавлено оборудование Id={equipment.Id}");
            IsDirty = true;
        }

        private void RegisterSensor(Sensor sensor, Branch? branch, double x, double y, double ratio)
        {
            sensor.X = x;
            sensor.Y = y;
            if (branch != null)
            {
                sensor.BranchId = branch.Id;
                sensor.Z = InterpolateZ(branch, ratio);
                if (!branch.Sensors.Contains(sensor))
                    branch.Sensors.Add(sensor);
            }

            Sensors.Add(sensor);
            SyncViewModels();
            Log($"Добавлен датчик Id={sensor.Id}");
            IsDirty = true;
        }

        private void RegisterSensor(Sensor sensor)
        {
            var branch = Branches.FirstOrDefault(b => b.Id == sensor.BranchId);
            if (branch != null && !branch.Sensors.Contains(sensor))
                branch.Sensors.Add(sensor);

            Sensors.Add(sensor);
            SyncViewModels();
            Log($"Добавлен датчик Id={sensor.Id}");
            IsDirty = true;
        }

        private void RegisterDamper(Damper damper)
        {
            var branch = Branches.FirstOrDefault(b => b.Id == damper.BranchId);
            if (branch != null && !branch.Dampers.Contains(damper))
                branch.Dampers.Add(damper);

            Dampers.Add(damper);
            SyncViewModels();
            Log($"Добавлена перемычка Id={damper.Id}");
            IsDirty = true;
        }

        private void RegisterPerson(Person person)
        {
            var branch = Branches.FirstOrDefault(b => b.Id == person.BranchId);
            if (branch != null && !branch.Persons.Contains(person))
                branch.Persons.Add(person);

            Persons.Add(person);
            SyncViewModels();
            Log($"Добавлен человек Id={person.Id}");
            IsDirty = true;
        }

        private double InterpolateZ(Branch branch, double ratio)
        {
            var start = GetNode(branch.StartNodeId);
            var end = GetNode(branch.EndNodeId);
            if (start == null || end == null) return 0;
            return start.Z + (end.Z - start.Z) * ratio;
        }


        private Task RunCalculationAsync()
        {
            if (SelectedMine == null && Mines.Any())
                SelectedMine = Mines.First();

            if (SelectedMine == null)
            {
                Log("В модели нет шахт для расчёта.");
                return Task.CompletedTask;
            }

            try
            {
                var (network, gasResult) = _calculationFacade.RunWithGas(SelectedMine);

                if (network.Converged)
                    Log($"Расчёт завершён, итераций: {network.Iterations}, макс. невязка: {network.MaxNodeResidual}");
                else
                {
                    Log("Расчёт не сошёлся.");
                    if (!string.IsNullOrWhiteSpace(network.Error))
                        Log("Причина: " + network.Error);
                    foreach (var reason in network.Reasons.Take(3))
                        Log("• " + reason);
                }

                if (gasResult.Success)
                    Log("Газовый расчёт выполнен успешно.");

                var reverseCount = Branches.Count(b => b.IsReverseFlow);
                if (reverseCount > 0)
                    Log($"Ветвей с обратным потоком: {reverseCount}");

                if (!string.IsNullOrWhiteSpace(network.LogFilePath))
                    Log($"Журнал расчёта сохранён: {network.LogFilePath}");

                SyncViewModels();
            }
            catch (Exception ex)
            {
                Log("Ошибка расчёта: " + ex.Message);
            }

            return Task.CompletedTask;
        }
        private bool _showColumnNodePressure = true;
        public bool ShowColumnNodePressure
        {
            get => _showColumnNodePressure;
            set
            {
                if (_showColumnNodePressure != value)
                {
                    _showColumnNodePressure = value;
                    OnPropertyChanged();
                }
            }
        }

        public void EditSelected()
        {
            // Пытаемся редактировать выработку
            var branch = Branches.FirstOrDefault(b => b.Id == SelectedEntityId);
            if (branch != null)
            {
                var wnd = new BranchEditorWindow(branch, this)
                {
                    Owner = Application.Current.MainWindow
                };
                wnd.ShowDialog(); // изменения уже «живут» в объекте через биндинги
                return;
            }

            // при желании: обработка других типов (узел/вентилятор/оборудование)
            MessageBox.Show($"Редактирование для типа Id={SelectedEntityId} пока не реализовано.");
        }

        public void DeleteSelected()
        {
            var branch = Branches.FirstOrDefault(b => b.Id == SelectedEntityId);
            if (branch != null) { Branches.Remove(branch); SyncViewModels(); return; }

            var node = Nodes.FirstOrDefault(n => n.Id == SelectedEntityId);
            if (node != null) { Nodes.Remove(node); SyncViewModels(); return; }

            var fan = Fans.FirstOrDefault(f => f.Id == SelectedEntityId);
            if (fan != null) { Fans.Remove(fan); SyncViewModels(); return; }

            var eq = Equipments.FirstOrDefault(e => e.Id == SelectedEntityId);
            if (eq != null) { Equipments.Remove(eq); SyncViewModels(); return; }

            var sensor = Sensors.FirstOrDefault(s => s.Id == SelectedEntityId);
            if (sensor != null) { Sensors.Remove(sensor); SyncViewModels(); return; }
        }

        public void StartMeasureDistance() => MessageBox.Show("Режим измерения расстояния включён.");
        public void StartMeasureAngle() => MessageBox.Show("Режим измерения угла включён.");

        // ==================== СЕРИАЛИЗАЦИЯ ====================
        private async Task SaveModelAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(CurrentFilePath))
                {
                    var dlg = new SaveFileDialog
                    {
                        Filter = "AeroMod Project (*.aeromod)|*.aeromod",
                        DefaultExt = ".aeromod"
                    };
                    if (dlg.ShowDialog() != true) return;
                    CurrentFilePath = dlg.FileName;
                }

                var dto = BuildDtoFromUi();
                await _serializer.SaveAsync(CurrentFilePath!, dto);

                IsDirty = false;
                Log($"Модель сохранена: {CurrentFilePath}");
            }
            catch (Exception ex)
            {
                Log("Ошибка сохранения: " + ex.Message);
            }
        }

        private async Task OpenModelAsync()
        {
            try
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "AeroMod Project (*.aeromod)|*.aeromod",
                    DefaultExt = ".aeromod"
                };
                if (dlg.ShowDialog() != true) return;

                var dto = await _serializer.LoadAsync(dlg.FileName);
                if (dto == null) return;

                ApplyDtoToUi(dto);
                CurrentFilePath = dlg.FileName;

                RecalculateAllBranches();
                await RunCalculationAsync();
                SelectedTabIndex = 0;

                IsDirty = false;
                Log($"Модель загружена: {CurrentFilePath}");
            }
            catch (Exception ex)
            {
                Log("Ошибка загрузки: " + ex.Message);
            }
        }

        private ProjectDto BuildDtoFromUi()
        {
            return new ProjectDto
            {
                Mines = Mines.ToList(),
                Plasts = Plasts.ToList(),
                Branches = Branches.ToList(),
                Nodes = Nodes.ToList(),
                Fans = Fans.ToList(),
                Dampers = Dampers.ToList(),
                Equipments = Equipments.ToList(),
                Sensors = Sensors.ToList(),
                Persons = Persons.ToList(),
                Crosscuts = Crosscuts.ToList(),
                View = new ViewStateDto
                {
                    SelectedTabIndex = SelectedTabIndex,
                    ColorMode = Mode.ToString(),
                    ShowLog = ShowLog,
                    LayerNodes = LayerNodes,
                    LayerBranches = LayerBranches,
                    LayerFans = LayerFans,
                    LayerDampers = LayerDampers,
                    LayerEquipments = LayerEquipments,
                    LayerSensors = LayerSensors,
                    LayerAnnotations = LayerAnnotations,
                    FilterActiveBranches = FilterActiveBranches,
                    FilterCritical = FilterCritical,
                    ShowBranchesTable = ShowBranchesTable,
                    ShowNodesTable = ShowNodesTable,
                    ShowFansTable = ShowFansTable,
                    ShowDampersTable = ShowDampersTable,
                    ShowColumnBranchId = ShowColumnBranchId,
                    ShowColumnBranchPlastId = ShowColumnBranchPlastId,
                    ShowColumnBranchStartNodeId = ShowColumnBranchStartNodeId,
                    ShowColumnBranchEndNodeId = ShowColumnBranchEndNodeId,
                    ShowColumnBranchName = ShowColumnBranchName,
                    ShowColumnBranchLength = ShowColumnBranchLength,
                    ShowColumnBranchCrossSection = ShowColumnBranchCrossSection,
                    ShowColumnBranchPerimeter = ShowColumnBranchPerimeter,
                    ShowColumnBranchSlopeAngle = ShowColumnBranchSlopeAngle,
                    ShowColumnBranchSupportType = ShowColumnBranchSupportType,
                    ShowColumnBranchCategory = ShowColumnBranchCategory,
                    ShowColumnBranchGeology = ShowColumnBranchGeology,
                    ShowColumnBranchState = ShowColumnBranchState,
                    ShowColumnBranchResistanceCalc = ShowColumnBranchResistanceCalc,
                    ShowColumnBranchResistanceFact = ShowColumnBranchResistanceFact,
                    ShowColumnBranchAirVelocity = ShowColumnBranchAirVelocity,
                    ShowColumnBranchQFact = ShowColumnBranchQFact,
                    ShowColumnBranchQCalc = ShowColumnBranchQCalc,
                    ShowColumnBranchDepression = ShowColumnBranchDepression,
                    ShowColumnBranchIsReverseFlow = ShowColumnBranchIsReverseFlow,
                    ShowColumnBranchGasEmission = ShowColumnBranchGasEmission,
                    ShowColumnBranchDegasification = ShowColumnBranchDegasification,
                    ShowColumnBranchWaterFlow = ShowColumnBranchWaterFlow,
                    ShowColumnBranchMethanePercent = ShowColumnBranchMethanePercent,
                    ShowColumnBranchCO2Percent = ShowColumnBranchCO2Percent,
                    ShowColumnBranchOxygenPercent = ShowColumnBranchOxygenPercent,
                    ShowColumnBranchRoughness = ShowColumnBranchRoughness,
                    ShowColumnBranchLeakageCoeff = ShowColumnBranchLeakageCoeff,
                    ShowColumnBranchDustIndex = ShowColumnBranchDustIndex,
                    ShowColumnBranchAirTemperature = ShowColumnBranchAirTemperature,
                    ShowColumnBranchHumidity = ShowColumnBranchHumidity,
                    ShowColumnBranchLastUpdated = ShowColumnBranchLastUpdated,
                    ShowColumnLength = ShowColumnLength,
                    ShowColumnCrossSection = ShowColumnCrossSection,
                    ShowColumnPerimeter = ShowColumnPerimeter,
                    ShowColumnResistance = ShowColumnResistance,
                    ShowColumnVelocity = ShowColumnVelocity,
                    ShowColumnMethane = ShowColumnMethane,
                    ShowColumnCO2 = ShowColumnCO2,
                    ShowColumnOxygen = ShowColumnOxygen,
                    ShowColumnNodeId = ShowColumnNodeId,
                    ShowColumnNodeX = ShowColumnNodeX,
                    ShowColumnNodeY = ShowColumnNodeY,
                    ShowColumnNodeZ = ShowColumnNodeZ,
                    ShowColumnNodeType = ShowColumnNodeType,
                    ShowColumnNodePressure = ShowColumnNodePressure,
                    ShowColumnNodeVelocity = ShowColumnNodeVelocity,
                    ShowColumnFanId = ShowColumnFanId,
                    ShowColumnFanName = ShowColumnFanName,
                    ShowColumnFanPower = ShowColumnFanPower,
                    ShowColumnFanCapacity = ShowColumnFanCapacity,
                    ShowColumnFanPressure = ShowColumnFanPressure,
                    ShowColumnFanEfficiency = ShowColumnFanEfficiency,
                    ShowColumnFanState = ShowColumnFanState,
                    ShowColumnDamperId = ShowColumnDamperId,
                    ShowColumnDamperType = ShowColumnDamperType,
                    ShowColumnDamperState = ShowColumnDamperState,
                    ShowColumnDamperOpening = ShowColumnDamperOpening,
                    ShowColumnPersonId = ShowColumnPersonId,
                    ShowColumnPersonName = ShowColumnPersonName,
                    ShowColumnPersonSpeed = ShowColumnPersonSpeed,
                    ShowColumnPersonStrength = ShowColumnPersonStrength,
                    ShowColumnPersonRole = ShowColumnPersonRole,
                    ShowColumnSensorId = ShowColumnSensorId,
                    ShowColumnSensorTag = ShowColumnSensorTag,
                    ShowColumnSensorType = ShowColumnSensorType,
                    ShowColumnSensorValue = ShowColumnSensorValue,
                    ShowColumnSensorThreshold = ShowColumnSensorThreshold,
                    ShowColumnSensorUnits = ShowColumnSensorUnits,
                    ShowColumnSensorStatus = ShowColumnSensorStatus
                }
            };
        }

        private void ApplyDtoToUi(ProjectDto dto)
        {
            var previousMineId = SelectedMine?.Id;
            var previousPlastId = SelectedPlast?.Id;

            Mines.Clear(); foreach (var m in dto.Mines) Mines.Add(m);
            Plasts.Clear(); foreach (var p in dto.Plasts) Plasts.Add(p);
            Branches.Clear(); foreach (var b in dto.Branches) Branches.Add(b);
            Nodes.Clear(); foreach (var n in dto.Nodes) Nodes.Add(n);
            Fans.Clear(); foreach (var f in dto.Fans) Fans.Add(f);
            Dampers.Clear(); foreach (var d in dto.Dampers) Dampers.Add(d);
            Equipments.Clear(); foreach (var e in dto.Equipments) Equipments.Add(e);
            Sensors.Clear(); foreach (var s in dto.Sensors) Sensors.Add(s);
            Persons.Clear(); foreach (var p in dto.Persons) Persons.Add(p);
            Crosscuts.Clear(); foreach (var c in dto.Crosscuts) Crosscuts.Add(c);

            RebuildHierarchy();
            SyncViewModels();

            SelectedMine = previousMineId.HasValue
                ? Mines.FirstOrDefault(m => m.Id == previousMineId.Value)
                : Mines.FirstOrDefault();

            if (SelectedMine == null && Mines.Count > 0)
                SelectedMine = Mines[0];

            if (SelectedMine != null)
            {
                SelectedPlast = previousPlastId.HasValue
                    ? SelectedMine.Plasts.FirstOrDefault(p => p.Id == previousPlastId.Value)
                        ?? Plasts.FirstOrDefault(p => p.Id == previousPlastId.Value)
                    : SelectedMine.Plasts.FirstOrDefault();

                if (SelectedPlast == null)
                    SelectedPlast = SelectedMine.Plasts.FirstOrDefault() ?? Plasts.FirstOrDefault();
            }
            else
            {
                SelectedPlast = previousPlastId.HasValue
                    ? Plasts.FirstOrDefault(p => p.Id == previousPlastId.Value)
                    : Plasts.FirstOrDefault();
            }

            if (dto.View != null)
            {
                SelectedTabIndex = dto.View.SelectedTabIndex;
                if (Enum.TryParse(dto.View.ColorMode, out VisualizationColorMode cm))
                    Mode = cm;
                ShowLog = dto.View.ShowLog;

                LayerNodes = dto.View.LayerNodes;
                LayerBranches = dto.View.LayerBranches;
                LayerFans = dto.View.LayerFans;
                LayerDampers = dto.View.LayerDampers;
                LayerEquipments = dto.View.LayerEquipments;
                LayerSensors = dto.View.LayerSensors;
                LayerAnnotations = dto.View.LayerAnnotations;

                FilterActiveBranches = dto.View.FilterActiveBranches;
                FilterCritical = dto.View.FilterCritical;

                ShowBranchesTable = dto.View.ShowBranchesTable;
                ShowNodesTable = dto.View.ShowNodesTable;
                ShowFansTable = dto.View.ShowFansTable;
                ShowDampersTable = dto.View.ShowDampersTable;

                ShowColumnBranchId = dto.View.ShowColumnBranchId;
                ShowColumnBranchPlastId = dto.View.ShowColumnBranchPlastId;
                ShowColumnBranchStartNodeId = dto.View.ShowColumnBranchStartNodeId;
                ShowColumnBranchEndNodeId = dto.View.ShowColumnBranchEndNodeId;
                ShowColumnBranchName = dto.View.ShowColumnBranchName;
                ShowColumnBranchLength = dto.View.ShowColumnBranchLength;
                ShowColumnBranchCrossSection = dto.View.ShowColumnBranchCrossSection;
                ShowColumnBranchPerimeter = dto.View.ShowColumnBranchPerimeter;
                ShowColumnBranchSlopeAngle = dto.View.ShowColumnBranchSlopeAngle;
                ShowColumnBranchSupportType = dto.View.ShowColumnBranchSupportType;
                ShowColumnBranchCategory = dto.View.ShowColumnBranchCategory;
                ShowColumnBranchGeology = dto.View.ShowColumnBranchGeology;
                ShowColumnBranchState = dto.View.ShowColumnBranchState;
                ShowColumnBranchResistanceCalc = dto.View.ShowColumnBranchResistanceCalc;
                ShowColumnBranchResistanceFact = dto.View.ShowColumnBranchResistanceFact;
                ShowColumnBranchAirVelocity = dto.View.ShowColumnBranchAirVelocity;
                ShowColumnBranchQFact = dto.View.ShowColumnBranchQFact;
                ShowColumnBranchQCalc = dto.View.ShowColumnBranchQCalc;
                ShowColumnBranchDepression = dto.View.ShowColumnBranchDepression;
                ShowColumnBranchIsReverseFlow = dto.View.ShowColumnBranchIsReverseFlow;
                ShowColumnBranchGasEmission = dto.View.ShowColumnBranchGasEmission;
                ShowColumnBranchDegasification = dto.View.ShowColumnBranchDegasification;
                ShowColumnBranchWaterFlow = dto.View.ShowColumnBranchWaterFlow;
                ShowColumnBranchMethanePercent = dto.View.ShowColumnBranchMethanePercent;
                ShowColumnBranchCO2Percent = dto.View.ShowColumnBranchCO2Percent;
                ShowColumnBranchOxygenPercent = dto.View.ShowColumnBranchOxygenPercent;
                ShowColumnBranchRoughness = dto.View.ShowColumnBranchRoughness;
                ShowColumnBranchLeakageCoeff = dto.View.ShowColumnBranchLeakageCoeff;
                ShowColumnBranchDustIndex = dto.View.ShowColumnBranchDustIndex;
                ShowColumnBranchAirTemperature = dto.View.ShowColumnBranchAirTemperature;
                ShowColumnBranchHumidity = dto.View.ShowColumnBranchHumidity;
                ShowColumnBranchLastUpdated = dto.View.ShowColumnBranchLastUpdated;

                ShowColumnLength = dto.View.ShowColumnLength;
                ShowColumnCrossSection = dto.View.ShowColumnCrossSection;
                ShowColumnPerimeter = dto.View.ShowColumnPerimeter;
                ShowColumnResistance = dto.View.ShowColumnResistance;
                ShowColumnVelocity = dto.View.ShowColumnVelocity;
                ShowColumnMethane = dto.View.ShowColumnMethane;
                ShowColumnCO2 = dto.View.ShowColumnCO2;
                ShowColumnOxygen = dto.View.ShowColumnOxygen;

                ShowColumnNodeId = dto.View.ShowColumnNodeId;
                ShowColumnNodeX = dto.View.ShowColumnNodeX;
                ShowColumnNodeY = dto.View.ShowColumnNodeY;
                ShowColumnNodeZ = dto.View.ShowColumnNodeZ;
                ShowColumnNodeType = dto.View.ShowColumnNodeType;
                ShowColumnNodePressure = dto.View.ShowColumnNodePressure;
                    ShowColumnNodeVelocity = dto.View.ShowColumnNodeVelocity;

                ShowColumnFanId = dto.View.ShowColumnFanId;
                ShowColumnFanName = dto.View.ShowColumnFanName;
                ShowColumnFanPower = dto.View.ShowColumnFanPower;
                ShowColumnFanCapacity = dto.View.ShowColumnFanCapacity;
                ShowColumnFanPressure = dto.View.ShowColumnFanPressure;
                ShowColumnFanEfficiency = dto.View.ShowColumnFanEfficiency;
                ShowColumnFanState = dto.View.ShowColumnFanState;

                ShowColumnDamperId = dto.View.ShowColumnDamperId;
                ShowColumnDamperType = dto.View.ShowColumnDamperType;
                ShowColumnDamperState = dto.View.ShowColumnDamperState;
                ShowColumnDamperOpening = dto.View.ShowColumnDamperOpening;

                ShowColumnPersonId = dto.View.ShowColumnPersonId;
                ShowColumnPersonName = dto.View.ShowColumnPersonName;
                ShowColumnPersonSpeed = dto.View.ShowColumnPersonSpeed;
                ShowColumnPersonStrength = dto.View.ShowColumnPersonStrength;
                ShowColumnPersonRole = dto.View.ShowColumnPersonRole;

                ShowColumnSensorId = dto.View.ShowColumnSensorId;
                ShowColumnSensorTag = dto.View.ShowColumnSensorTag;
                ShowColumnSensorType = dto.View.ShowColumnSensorType;
                ShowColumnSensorValue = dto.View.ShowColumnSensorValue;
                ShowColumnSensorThreshold = dto.View.ShowColumnSensorThreshold;
                ShowColumnSensorUnits = dto.View.ShowColumnSensorUnits;
                ShowColumnSensorStatus = dto.View.ShowColumnSensorStatus;
            }
        }

        private void RecalculateAllBranches()
        {
            foreach (var branch in Branches)
            {
                var start = Nodes.FirstOrDefault(n => n.Id == branch.StartNodeId);
                var end = Nodes.FirstOrDefault(n => n.Id == branch.EndNodeId);
                _branchMetricsService.Recalculate(branch, start, end);
            }

            SyncViewModels();
        }

        private void RebuildHierarchy()
        {
            var plastMap = new Dictionary<int, Plast>();
            foreach (var plast in Plasts)
            {
                if (plast.Id == 0) continue;
                plastMap.TryAdd(plast.Id, plast);
            }

            var branchMap = new Dictionary<int, Branch>();
            foreach (var branch in Branches)
            {
                if (branch.Id == 0) continue;
                branchMap.TryAdd(branch.Id, branch);
            }
            var assignedPlasts = new HashSet<int>();

            foreach (var mine in Mines)
            {
                var plastIds = mine.Plasts.Select(p => p.Id).Where(id => id != 0).Distinct().ToList();
                mine.Plasts.Clear();
                foreach (var id in plastIds)
                {
                    if (plastMap.TryGetValue(id, out var plast))
                    {
                        mine.Plasts.Add(plast);
                        assignedPlasts.Add(id);
                    }
                }
            }

            if (Mines.Count == 1 && assignedPlasts.Count == 0)
            {
                foreach (var plast in Plasts)
                {
                    Mines[0].Plasts.Add(plast);
                    assignedPlasts.Add(plast.Id);
                }
            }
            else if (assignedPlasts.Count < plastMap.Count && Mines.Count > 0)
            {
                var remaining = plastMap.Keys.Except(assignedPlasts).ToList();
                int mineIndex = 0;
                foreach (var id in remaining)
                {
                    var mine = Mines[mineIndex % Mines.Count];
                    mine.Plasts.Add(plastMap[id]);
                    mineIndex++;
                }
            }

            foreach (var plast in Plasts)
                plast.Branches.Clear();

            foreach (var branch in Branches)
            {
                branch.Nodes.Clear();
                branch.Equipments.Clear();
                branch.Sensors.Clear();
                branch.Fans.Clear();
                branch.Dampers.Clear();
                branch.Persons.Clear();
                branch.Crosscuts.Clear();

                if (plastMap.TryGetValue(branch.PlastId, out var plast))
                    plast.Branches.Add(branch);
            }

            var nodeMap = new Dictionary<int, Node>();
            foreach (var node in Nodes)
            {
                if (node.Id == 0) continue;
                nodeMap.TryAdd(node.Id, node);
            }
            foreach (var branch in Branches)
            {
                if (nodeMap.TryGetValue(branch.StartNodeId, out var start))
                    branch.Nodes.Add(start);
                if (nodeMap.TryGetValue(branch.EndNodeId, out var end) && end != start)
                    branch.Nodes.Add(end);
            }

            foreach (var equipment in Equipments)
                if (branchMap.TryGetValue(equipment.BranchId, out var branch))
                    branch.Equipments.Add(equipment);

            foreach (var sensor in Sensors)
                if (branchMap.TryGetValue(sensor.BranchId, out var branch))
                    branch.Sensors.Add(sensor);

            foreach (var fan in Fans)
                if (fan.BranchId.HasValue && branchMap.TryGetValue(fan.BranchId.Value, out var branch))
                    branch.Fans.Add(fan);

            foreach (var damper in Dampers)
                if (branchMap.TryGetValue(damper.BranchId, out var branch))
                    branch.Dampers.Add(damper);

            foreach (var person in Persons)
                if (branchMap.TryGetValue(person.BranchId, out var branch))
                    branch.Persons.Add(person);

            foreach (var crosscut in Crosscuts)
                if (branchMap.TryGetValue(crosscut.BranchId, out var branch))
                    branch.Crosscuts.Add(crosscut);
        }

        // ==================== СИНХРОНИЗАЦИЯ VM ====================
        private void SyncViewModels()
        {
            BranchesVm.Clear();
            foreach (var b in Branches) BranchesVm.Add(new BranchViewModel(b));

            NodesVm.Clear();
            foreach (var n in Nodes) NodesVm.Add(new NodeViewModel(n));

            FansVm.Clear();
            foreach (var f in Fans) FansVm.Add(new FanViewModel(f));

            DampersVm.Clear();
            foreach (var d in Dampers) DampersVm.Add(new DamperViewModel(d));

            EquipmentsVm.Clear();
            foreach (var e in Equipments) EquipmentsVm.Add(new EquipmentViewModel(e));

            SensorsVm.Clear();
            foreach (var s in Sensors) SensorsVm.Add(new SensorViewModel(s));

            PersonsVm.Clear();
            foreach (var p in Persons) PersonsVm.Add(new PersonViewModel(p));

            CrosscutsVm.Clear();
            foreach (var c in Crosscuts) CrosscutsVm.Add(new CrosscutViewModel(c));
        }
    }
}
