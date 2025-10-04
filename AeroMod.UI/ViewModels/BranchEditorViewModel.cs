using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;
using AeroMod.UI.ViewModels;

namespace AeroMod.UI.ViewModels.BranchEditor
{
    /// <summary>
    /// ViewModel окна редактирования выработки.
    /// </summary>
    public partial class BranchEditorViewModel : BaseViewModel
    {
        private readonly Branch _originalBranch;
        private readonly MainWindowViewModel? _mainVm;

        public BranchEditorViewModel(Branch branch, MainWindowViewModel? mainVm)
        {
            _originalBranch = branch ?? throw new ArgumentNullException(nameof(branch));
            _mainVm = mainVm;

            EditableBranch = CloneBranch(_originalBranch);

            SchemaViewModel = new BranchSchemaViewModel(EditableBranch, _mainVm);
            SchemaViewModel.SchemaInvalidated += OnSchemaInvalidated;
            SchemaViewModel.RefreshGeometry();
            RefreshNodes();

            SaveCommand = new RelayCommand(_ => SaveChanges());
            CancelCommand = new RelayCommand(_ => CancelEditing());
            RecalculateCommand = new RelayCommand(_ => RequestRecalculation());
        }

        public Branch EditableBranch { get; }

        public BranchSchemaViewModel SchemaViewModel { get; }

        public void RefreshContents()
        {
            SchemaViewModel.RefreshGeometry();
            RefreshNodes();
            RefreshAdjacency();
        }

        public Array SupportTypes { get; } = Enum.GetValues(typeof(SupportType));
        public Array BranchCategories { get; } = Enum.GetValues(typeof(BranchCategory));
        public Array BranchStates { get; } = Enum.GetValues(typeof(BranchState));
        public Array BranchShapes { get; } = Enum.GetValues(typeof(BranchShape));
        public Array GeologyTypes { get; } = Enum.GetValues(typeof(GeologyType));

        public Action? CloseAction { get; set; }
        public Action? CancelAction { get; set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand RecalculateCommand { get; }

        private static Branch CloneBranch(Branch source)
        {
            var clone = new Branch
            {
                Id = source.Id,
                PlastId = source.PlastId,
                StartNodeId = source.StartNodeId,
                EndNodeId = source.EndNodeId,
                Name = source.Name,
                Length = source.Length,
                CrossSectionArea = source.CrossSectionArea,
                CrossSectionWidth = source.CrossSectionWidth,
                CrossSectionHeight = source.CrossSectionHeight,
                Perimeter = source.Perimeter,
                CalculatedPerimeter = source.CalculatedPerimeter,
                HydraulicDiameter = source.HydraulicDiameter,
                SlopeAngle = source.SlopeAngle,
                SupportType = source.SupportType,
                Shape = source.Shape,
                Category = source.Category,
                Geology = source.Geology,
                State = source.State,
                ResistanceCalc = source.ResistanceCalc,
                ResistanceFact = source.ResistanceFact,
                AirVelocity = source.AirVelocity,
                QFact = source.QFact,
                QCalc = source.QCalc,
                Depression = source.Depression,
                GasEmission = source.GasEmission,
                Degasification = source.Degasification,
                WaterFlow = source.WaterFlow,
                MethanePercent = source.MethanePercent,
                CO2Percent = source.CO2Percent,
                OxygenPercent = source.OxygenPercent,
                Roughness = source.Roughness,
                LeakageCoeff = source.LeakageCoeff,
                DustIndex = source.DustIndex,
                AirTemperature = source.AirTemperature,
                Humidity = source.Humidity,
                LastUpdated = source.LastUpdated
            };

            foreach (var node in source.Nodes)
                clone.Nodes.Add(node);

            foreach (var equipment in source.Equipments)
                clone.Equipments.Add(CloneEquipment(equipment));

            foreach (var sensor in source.Sensors)
                clone.Sensors.Add(CloneSensor(sensor));

            foreach (var fan in source.Fans)
                clone.Fans.Add(CloneFan(fan));

            foreach (var damper in source.Dampers)
                clone.Dampers.Add(CloneDamper(damper));

            foreach (var person in source.Persons)
                clone.Persons.Add(person);

            foreach (var crosscut in source.Crosscuts)
                clone.Crosscuts.Add(crosscut);

            foreach (var history in source.History)
                clone.History.Add(history);

            return clone;
        }

        private static Equipment CloneEquipment(Equipment source)
        {
            return new Equipment
            {
                Id = source.Id,
                BranchId = source.BranchId,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Name = source.Name,
                Category = source.Category,
                Resistance = source.Resistance,
                OccupiedArea = source.OccupiedArea,
                Parameters = source.Parameters != null
                    ? new Dictionary<string, double>(source.Parameters)
                    : new Dictionary<string, double>()
            };
        }

        private static Sensor CloneSensor(Sensor source)
        {
            return new Sensor
            {
                Id = source.Id,
                BranchId = source.BranchId,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Type = source.Type,
                Value = source.Value,
                Units = source.Units,
                Tag = source.Tag,
                AlarmThreshold = source.AlarmThreshold,
                AvgWindow = source.AvgWindow,
                Reliability = source.Reliability,
                Threshold = source.Threshold
            };
        }

        private static Fan CloneFan(Fan source)
        {
            return new Fan
            {
                Id = source.Id,
                BranchId = source.BranchId,
                Name = source.Name,
                Power = source.Power,
                Capacity = source.Capacity,
                Pressure = source.Pressure,
                State = source.State,
                Type = source.Type,
                Efficiency = source.Efficiency,
                IsReversible = source.IsReversible,
                RotationSpeed = source.RotationSpeed,
                SwitchTime = source.SwitchTime,
                BladeAngle = source.BladeAngle,
                ExplosionProofClass = source.ExplosionProofClass,
                X = source.X,
                Y = source.Y,
                Z = source.Z
            };
        }

        private static Damper CloneDamper(Damper source)
        {
            return new Damper
            {
                Id = source.Id,
                BranchId = source.BranchId,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Type = source.Type,
                Position = source.Position,
                Kv = source.Kv,
                ActuationTime = source.ActuationTime,
                FailState = source.FailState
            };
        }

        private void SaveChanges()
        {
            var previousId = _originalBranch.Id;
            CopyBranchValues(EditableBranch, _originalBranch);
            _originalBranch.LastUpdated = DateTime.UtcNow;
            AlignChildBranchIds(_originalBranch);
            SyncGlobalCollections(previousId);
            CloseAction?.Invoke();
        }

        private static void CopyBranchValues(Branch from, Branch to)
        {
            to.Id = from.Id;
            to.PlastId = from.PlastId;
            to.StartNodeId = from.StartNodeId;
            to.EndNodeId = from.EndNodeId;
            to.Name = from.Name;
            to.Length = from.Length;
            to.CrossSectionArea = from.CrossSectionArea;
            to.CrossSectionWidth = from.CrossSectionWidth;
            to.CrossSectionHeight = from.CrossSectionHeight;
            to.Perimeter = from.Perimeter;
            to.CalculatedPerimeter = from.CalculatedPerimeter;
            to.HydraulicDiameter = from.HydraulicDiameter;
            to.SlopeAngle = from.SlopeAngle;
            to.SupportType = from.SupportType;
            to.Shape = from.Shape;
            to.Category = from.Category;
            to.Geology = from.Geology;
            to.State = from.State;
            to.ResistanceCalc = from.ResistanceCalc;
            to.ResistanceFact = from.ResistanceFact;
            to.AirVelocity = from.AirVelocity;
            to.QFact = from.QFact;
            to.QCalc = from.QCalc;
            to.Depression = from.Depression;
            to.GasEmission = from.GasEmission;
            to.Degasification = from.Degasification;
            to.WaterFlow = from.WaterFlow;
            to.MethanePercent = from.MethanePercent;
            to.CO2Percent = from.CO2Percent;
            to.OxygenPercent = from.OxygenPercent;
            to.Roughness = from.Roughness;
            to.LeakageCoeff = from.LeakageCoeff;
            to.DustIndex = from.DustIndex;
            to.AirTemperature = from.AirTemperature;
            to.Humidity = from.Humidity;

            ReplaceCollection(to.Equipments, from.Equipments, CloneEquipment);
            ReplaceCollection(to.Sensors, from.Sensors, CloneSensor);
            ReplaceCollection(to.Fans, from.Fans, CloneFan);
            ReplaceCollection(to.Dampers, from.Dampers, CloneDamper);
        }

        private static void ReplaceCollection<T>(ObservableCollection<T> target, ObservableCollection<T> source, Func<T, T> clone)
        {
            target.Clear();
            foreach (var item in source)
                target.Add(clone(item));
        }

        private static void AlignChildBranchIds(Branch branch)
        {
            foreach (var equipment in branch.Equipments)
                equipment.BranchId = branch.Id;

            foreach (var sensor in branch.Sensors)
                sensor.BranchId = branch.Id;

            foreach (var fan in branch.Fans)
                fan.BranchId = branch.Id;

            foreach (var damper in branch.Dampers)
                damper.BranchId = branch.Id;

            foreach (var person in branch.Persons)
                person.BranchId = branch.Id;

            foreach (var crosscut in branch.Crosscuts)
                crosscut.BranchId = branch.Id;
        }

        private void SyncGlobalCollections(int previousBranchId)
        {
            if (_mainVm == null)
                return;

            var newBranchId = _originalBranch.Id;
            SyncCollection(_mainVm.Equipments, _originalBranch.Equipments, e => e.BranchId, (e, id) => e.BranchId = id, previousBranchId, newBranchId);
            SyncCollection(_mainVm.Sensors, _originalBranch.Sensors, s => s.BranchId, (s, id) => s.BranchId = id, previousBranchId, newBranchId);
            SyncCollection(_mainVm.Fans, _originalBranch.Fans, f => f.BranchId ?? 0, (f, id) => f.BranchId = id, previousBranchId, newBranchId);
            SyncCollection(_mainVm.Dampers, _originalBranch.Dampers, d => d.BranchId, (d, id) => d.BranchId = id, previousBranchId, newBranchId);
            SyncCollection(_mainVm.Persons, _originalBranch.Persons, p => p.BranchId, (p, id) => p.BranchId = id, previousBranchId, newBranchId);
            SyncCollection(_mainVm.Crosscuts, _originalBranch.Crosscuts, c => c.BranchId, (c, id) => c.BranchId = id, previousBranchId, newBranchId);
        }

        private static void SyncCollection<T>(ObservableCollection<T> global,
                                              ObservableCollection<T> branchItems,
                                              Func<T, int> branchIdGetter,
                                              Action<T, int> branchIdSetter,
                                              int previousBranchId,
                                              int newBranchId)
        {
            var toRemove = global.Where(item =>
            {
                var id = branchIdGetter(item);
                return id == previousBranchId || id == newBranchId;
            }).ToList();
            foreach (var item in toRemove)
                global.Remove(item);

            foreach (var item in branchItems)
            {
                branchIdSetter(item, newBranchId);
                global.Add(item);
            }
        }

        private void CancelEditing()
        {
            if (CancelAction != null)
                CancelAction();
            else
                CloseAction?.Invoke();
        }

        private void RequestRecalculation()
        {
            SchemaViewModel.CalculateDerived();

            if (_mainVm?.RunCalcCommand != null && _mainVm.RunCalcCommand.CanExecute(null))
                _mainVm.RunCalcCommand.Execute(null);
        }

        private void OnSchemaInvalidated(object? sender, EventArgs e)
        {
            EditableBranch.Length = SchemaViewModel.BranchLength;
            EditableBranch.SlopeAngle = SchemaViewModel.BranchSlope;
            OnPropertyChanged(nameof(EditableBranch));
        }
    }
}
