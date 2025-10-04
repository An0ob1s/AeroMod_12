using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Services;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.BranchEditor
{
    /// <summary>
    /// ViewModel, управляющая визуализацией и редактированием схемы выработки.
    /// </summary>
    public class BranchSchemaViewModel : BaseViewModel
    {
        private readonly Branch _branch;
        private readonly MainWindowViewModel? _mainVm;
        private readonly IBranchMetricsService _metricsService;
        private int _tempId = -1;

        public BranchSchemaViewModel(Branch branch, MainWindowViewModel? mainVm, IBranchMetricsService? metricsService = null)
        {
            _branch = branch ?? throw new ArgumentNullException(nameof(branch));
            _mainVm = mainVm;
            _metricsService = metricsService ?? new BranchMetricsService();

            _branch.Equipments.CollectionChanged += OnCollectionsChanged;
            _branch.Sensors.CollectionChanged += OnCollectionsChanged;
            _branch.Fans.CollectionChanged += OnCollectionsChanged;
            _branch.Dampers.CollectionChanged += OnCollectionsChanged;

            SubscribeEntityChanges(_branch.Equipments);
            SubscribeEntityChanges(_branch.Sensors);
            SubscribeEntityChanges(_branch.Fans);
            SubscribeEntityChanges(_branch.Dampers);

            CalculateCommand = new RelayCommand(_ => CalculateDerived());
        }

        public event EventHandler? SchemaInvalidated;

        public ICommand CalculateCommand { get; }

        public Branch Branch => _branch;

        public Node? StartNode => _mainVm?.Nodes.FirstOrDefault(n => n.Id == _branch.StartNodeId);
        public Node? EndNode => _mainVm?.Nodes.FirstOrDefault(n => n.Id == _branch.EndNodeId);

        public double BranchLength
        {
            get
            {
                if (StartNode is { } start && EndNode is { } end)
                {
                    var dx = end.X - start.X;
                    var dy = end.Y - start.Y;
                    var dz = end.Z - start.Z;
                    var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    return double.IsFinite(length) ? length : _branch.Length;
                }

                return _branch.Length;
            }
        }

        public double BranchSlope
        {
            get
            {
                if (StartNode is { } start && EndNode is { } end)
                {
                    var dz = end.Z - start.Z;
                    var horizontal = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2));
                    if (horizontal <= double.Epsilon)
                        return 0;
                    var angle = Math.Atan2(dz, horizontal) * 180 / Math.PI;
                    return double.IsFinite(angle) ? angle : _branch.SlopeAngle;
                }

                return _branch.SlopeAngle;
            }
        }

        public double CalculatedFlow => _branch.QCalc;
        public double CalculatedResistance => _branch.ResistanceCalc;
        public double CalculatedVelocity => _branch.AirVelocity;
        public double CalculatedDepression => _branch.Depression;
        public double CalculatedPerimeter => _branch.CalculatedPerimeter;
        public double CalculatedHydraulicDiameter => _branch.HydraulicDiameter;

        public void RefreshGeometry()
        {
            _metricsService.Recalculate(_branch, StartNode, EndNode);
            OnPropertyChanged(nameof(BranchLength));
            OnPropertyChanged(nameof(BranchSlope));
            OnPropertyChanged(nameof(StartNode));
            OnPropertyChanged(nameof(EndNode));
            OnPropertyChanged(nameof(CalculatedFlow));
            OnPropertyChanged(nameof(CalculatedResistance));
            OnPropertyChanged(nameof(CalculatedVelocity));
            OnPropertyChanged(nameof(CalculatedDepression));
            OnPropertyChanged(nameof(CalculatedPerimeter));
            OnPropertyChanged(nameof(CalculatedHydraulicDiameter));
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void UpdateEntityPosition(object entity, double x, double y)
        {
            switch (entity)
            {
                case Equipment equipment:
                    equipment.X = x;
                    equipment.Y = y;
                    break;
                case Sensor sensor:
                    sensor.X = x;
                    sensor.Y = y;
                    break;
                case Fan fan:
                    fan.X = x;
                    fan.Y = y;
                    break;
                case Damper damper:
                    damper.X = x;
                    damper.Y = y;
                    damper.Position = CalculatePositionAlongBranch(x, y);
                    break;
            }

            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void AddEquipment(Point worldPoint)
        {
            var eq = new Equipment
            {
                Id = GenerateTempId(),
                BranchId = _branch.Id,
                Name = "Оборудование",
                Category = EquipmentCategory.Misc,
                X = worldPoint.X,
                Y = worldPoint.Y,
                Z = StartNode?.Z ?? 0
            };
            _branch.Equipments.Add(eq);
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void AddSensor(Point worldPoint)
        {
            var sensor = new Sensor
            {
                Id = GenerateTempId(),
                BranchId = _branch.Id,
                Tag = "Датчик",
                Type = SensorType.CH4,
                Units = "%",
                Threshold = 1,
                AlarmThreshold = 2,
                X = worldPoint.X,
                Y = worldPoint.Y,
                Z = StartNode?.Z ?? 0
            };
            _branch.Sensors.Add(sensor);
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void AddFan(Point worldPoint)
        {
            var fan = new Fan
            {
                Id = GenerateTempId(),
                BranchId = _branch.Id,
                Name = "Вентилятор",
                Type = FanType.Auxiliary,
                Capacity = 10,
                Pressure = 100,
                X = worldPoint.X,
                Y = worldPoint.Y,
                Z = StartNode?.Z ?? 0
            };
            _branch.Fans.Add(fan);
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void AddDamper(Point worldPoint)
        {
            var damper = new Damper
            {
                Id = GenerateTempId(),
                BranchId = _branch.Id,
                X = worldPoint.X,
                Y = worldPoint.Y,
                Z = StartNode?.Z ?? 0,
                Position = BranchLength * 0.5,
                FailState = DamperFailState.Unknown
            };
            _branch.Dampers.Add(damper);
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveEntity(object entity)
        {
            switch (entity)
            {
                case Equipment equipment:
                    _branch.Equipments.Remove(equipment);
                    break;
                case Sensor sensor:
                    _branch.Sensors.Remove(sensor);
                    break;
                case Fan fan:
                    _branch.Fans.Remove(fan);
                    break;
                case Damper damper:
                    _branch.Dampers.Remove(damper);
                    break;
            }

            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        public void CalculateDerived()
        {
            _metricsService.Recalculate(_branch, StartNode, EndNode);

            OnPropertyChanged(nameof(BranchLength));
            OnPropertyChanged(nameof(BranchSlope));
            OnPropertyChanged(nameof(CalculatedFlow));
            OnPropertyChanged(nameof(CalculatedResistance));
            OnPropertyChanged(nameof(CalculatedVelocity));
            OnPropertyChanged(nameof(CalculatedDepression));
            OnPropertyChanged(nameof(CalculatedPerimeter));
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        private void OnCollectionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (var item in e.OldItems)
                    UnsubscribeEntity(item);
            }
            if (e.NewItems != null)
            {
                foreach (var item in e.NewItems)
                    SubscribeEntity(item);
            }

            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        private void SubscribeEntityChanges<T>(System.Collections.Generic.IEnumerable<T> collection)
        {
            foreach (var item in collection)
                SubscribeEntity(item);
        }

        private void SubscribeEntity(object? entity)
        {
            if (entity is INotifyPropertyChanged npc)
                npc.PropertyChanged += OnEntityPropertyChanged;
        }

        private void UnsubscribeEntity(object? entity)
        {
            if (entity is INotifyPropertyChanged npc)
                npc.PropertyChanged -= OnEntityPropertyChanged;
        }

        private void OnEntityPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            SchemaInvalidated?.Invoke(this, EventArgs.Empty);
        }

        private int GenerateTempId() => Interlocked.Decrement(ref _tempId);

        private double CalculatePositionAlongBranch(double x, double y)
        {
            if (StartNode is null || EndNode is null)
                return 0;

            var start = new Vector(StartNode.X, StartNode.Y);
            var end = new Vector(EndNode.X, EndNode.Y);
            var direction = end - start;
            var lengthSquared = direction.X * direction.X + direction.Y * direction.Y;
            if (lengthSquared <= double.Epsilon)
                return 0;

            var point = new Vector(x, y);
            var projection = ((point.X - start.X) * direction.X + (point.Y - start.Y) * direction.Y) / lengthSquared;
            projection = Math.Clamp(projection, 0, 1);
            return BranchLength * projection;
        }

        // Расчёт положения перемычки оставляем локально, т.к. зависит от взаимодействия с UI.
    }
}
