using System;
using System.Linq;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class EquipmentEditorViewModel : BaseViewModel
    {
        private readonly Equipment _original;

        public EquipmentEditorViewModel(Equipment equipment)
        {
            _original = equipment ?? throw new ArgumentNullException(nameof(equipment));
            EditableEquipment = Clone(equipment);
            Categories = Enum.GetValues(typeof(EquipmentCategory));

            _parametersText = SerializeParameters(EditableEquipment.Parameters);

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Equipment EditableEquipment { get; }

        public Array Categories { get; }

        private string _parametersText;
        public string ParametersText
        {
            get => _parametersText;
            set => Set(ref _parametersText, value);
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            EditableEquipment.Parameters = ParseParameters(ParametersText);
            Copy(EditableEquipment, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Equipment Clone(Equipment source)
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
                Parameters = new System.Collections.Generic.Dictionary<string, double>(source.Parameters)
            };
        }

        private static void Copy(Equipment source, Equipment target)
        {
            target.BranchId = source.BranchId;
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
            target.Name = source.Name;
            target.Category = source.Category;
            target.Resistance = source.Resistance;
            target.OccupiedArea = source.OccupiedArea;
            target.Parameters = new System.Collections.Generic.Dictionary<string, double>(source.Parameters);
        }

        private static string SerializeParameters(System.Collections.Generic.IDictionary<string, double> parameters)
        {
            if (parameters.Count == 0)
                return string.Empty;

            return string.Join(Environment.NewLine, parameters.Select(kv => $"{kv.Key}={kv.Value}"));
        }

        private static System.Collections.Generic.Dictionary<string, double> ParseParameters(string? text)
        {
            var result = new System.Collections.Generic.Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text))
                return result;

            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var parts = line.Split('=');
                if (parts.Length != 2)
                    continue;

                var key = parts[0].Trim();
                var valuePart = parts[1].Trim().Replace(',', '.');
                if (double.TryParse(valuePart, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    if (!string.IsNullOrEmpty(key))
                        result[key] = value;
                }
            }

            return result;
        }
    }
}
