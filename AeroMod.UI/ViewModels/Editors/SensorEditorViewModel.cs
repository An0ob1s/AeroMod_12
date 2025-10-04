using System;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class SensorEditorViewModel : BaseViewModel
    {
        private readonly Sensor _original;

        public SensorEditorViewModel(Sensor sensor)
        {
            _original = sensor ?? throw new ArgumentNullException(nameof(sensor));
            EditableSensor = Clone(sensor);
            SensorTypes = Enum.GetValues(typeof(SensorType));

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Sensor EditableSensor { get; }

        public Array SensorTypes { get; }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            if (EditableSensor.Type != SensorType.Unknown && string.IsNullOrWhiteSpace(EditableSensor.Units))
            {
                EditableSensor.Units = EditableSensor.Type.GetDefaultUnits();
            }

            Copy(EditableSensor, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Sensor Clone(Sensor source)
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

        private static void Copy(Sensor source, Sensor target)
        {
            target.BranchId = source.BranchId;
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
            target.Type = source.Type;
            target.Value = source.Value;
            target.Units = source.Units;
            target.Tag = source.Tag;
            target.AlarmThreshold = source.AlarmThreshold;
            target.AvgWindow = source.AvgWindow;
            target.Reliability = source.Reliability;
            target.Threshold = source.Threshold;
        }
    }
}
