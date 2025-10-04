using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    /// <summary>
    /// ViewModel для выработки (ветви вентиляционной сети шахты).
    /// </summary>
    public class BranchViewModel : EntityViewModel<Branch>
    {
        public bool UseManualTemperature { get; set; }
        public bool UseManualHumidity { get; set; }
        public bool UseManualDust { get; set; }

        public BranchViewModel(Branch domain) : base(domain) { }

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }

        public int PlastId { get => Domain.PlastId; set { Domain.PlastId = value; OnPropertyChanged(); } }
        public int StartNodeId { get => Domain.StartNodeId; set { Domain.StartNodeId = value; OnPropertyChanged(); } }
        public int EndNodeId { get => Domain.EndNodeId; set { Domain.EndNodeId = value; OnPropertyChanged(); } }

        public string Name { get => Domain.Name; set { Domain.Name = value; OnPropertyChanged(); } }

        // Геометрические параметры
        public double Length { get => Domain.Length; set { Domain.Length = value; OnPropertyChanged(); } }
        public double CrossSectionArea { get => Domain.CrossSectionArea; set { Domain.CrossSectionArea = value; OnPropertyChanged(); } }
        public double CrossSectionWidth { get => Domain.CrossSectionWidth; set { Domain.CrossSectionWidth = value; OnPropertyChanged(); } }
        public double CrossSectionHeight { get => Domain.CrossSectionHeight; set { Domain.CrossSectionHeight = value; OnPropertyChanged(); } }
        public double Perimeter { get => Domain.Perimeter; set { Domain.Perimeter = value; OnPropertyChanged(); } }
        public double CalculatedPerimeter { get => Domain.CalculatedPerimeter; set { Domain.CalculatedPerimeter = value; OnPropertyChanged(); } }
        public double HydraulicDiameter { get => Domain.HydraulicDiameter; set { Domain.HydraulicDiameter = value; OnPropertyChanged(); } }
        public double SlopeAngle { get => Domain.SlopeAngle; set { Domain.SlopeAngle = value; OnPropertyChanged(); } }

        // Классификация
        public SupportType SupportType { get => Domain.SupportType; set { Domain.SupportType = value; OnPropertyChanged(); } }
        public BranchCategory Category { get => Domain.Category; set { Domain.Category = value; OnPropertyChanged(); } }
        public GeologyType Geology { get => Domain.Geology; set { Domain.Geology = value; OnPropertyChanged(); } }
        public BranchState State { get => Domain.State; set { Domain.State = value; OnPropertyChanged(); } }

        // Аэродинамика
        public double ResistanceCalc { get => Domain.ResistanceCalc; set { Domain.ResistanceCalc = value; OnPropertyChanged(); } }
        public double ResistanceFact { get => Domain.ResistanceFact; set { Domain.ResistanceFact = value; OnPropertyChanged(); } }
        public double AirVelocity { get => Domain.AirVelocity; set { Domain.AirVelocity = value; OnPropertyChanged(); } }
        public double QFact { get => Domain.QFact; set { Domain.QFact = value; OnPropertyChanged(); } }
        public double QCalc { get => Domain.QCalc; set { Domain.QCalc = value; OnPropertyChanged(); } }
        public double Depression { get => Domain.Depression; set { Domain.Depression = value; OnPropertyChanged(); } }
        public double LeakFlowCalc { get => Domain.LeakFlowCalc; set { Domain.LeakFlowCalc = value; OnPropertyChanged(); } }
        public bool IsReverseFlow { get => Domain.IsReverseFlow; set { Domain.IsReverseFlow = value; OnPropertyChanged(); } }

        // Газ и вода
        public double GasEmission { get => Domain.GasEmission; set { Domain.GasEmission = value; OnPropertyChanged(); } }
        public double Degasification { get => Domain.Degasification; set { Domain.Degasification = value; OnPropertyChanged(); } }
        public double WaterFlow { get => Domain.WaterFlow; set { Domain.WaterFlow = value; OnPropertyChanged(); } }

        // Газовая обстановка
        public double MethanePercent { get => Domain.MethanePercent; set { Domain.MethanePercent = value; OnPropertyChanged(); } }
        public double CO2Percent { get => Domain.CO2Percent; set { Domain.CO2Percent = value; OnPropertyChanged(); } }
        public double OxygenPercent { get => Domain.OxygenPercent; set { Domain.OxygenPercent = value; OnPropertyChanged(); } }

        // Дополнительные факторы
        public double Roughness { get => Domain.Roughness; set { Domain.Roughness = value; OnPropertyChanged(); } }
        public double LeakageCoeff { get => Domain.LeakageCoeff; set { Domain.LeakageCoeff = value; OnPropertyChanged(); } }
        public double DustIndex { get => Domain.DustIndex; set { Domain.DustIndex = value; OnPropertyChanged(); } }
        public double AirTemperature { get => Domain.AirTemperature; set { Domain.AirTemperature = value; OnPropertyChanged(); } }
        public double Humidity { get => Domain.Humidity; set { Domain.Humidity = value; OnPropertyChanged(); } }

        // Для симуляций
        public DateTime LastUpdated { get => Domain.LastUpdated; set { Domain.LastUpdated = value; OnPropertyChanged(); } }
        public ObservableCollection<string> History => Domain.History;

        // ---- Алиасы для XAML ----
        public double Velocity { get => Domain.Velocity; set { Domain.Velocity = value; OnPropertyChanged(); } }
        public double DegasificationFlow { get => Domain.DegasificationFlow; set { Domain.DegasificationFlow = value; OnPropertyChanged(); } }
        public double Leakage { get => Domain.Leakage; set { Domain.Leakage = value; OnPropertyChanged(); } }
        public double Dust { get => Domain.Dust; set { Domain.Dust = value; OnPropertyChanged(); } }
        public double Temperature { get => Domain.Temperature; set { Domain.Temperature = value; OnPropertyChanged(); } }

        // Навигационные коллекции
        public IReadOnlyCollection<Node> Nodes => Domain.Nodes;
        public IReadOnlyCollection<Equipment> Equipments => Domain.Equipments;
        public IReadOnlyCollection<Sensor> Sensors => Domain.Sensors;
        public IReadOnlyCollection<Obstruction> Obstructions => Domain.Obstructions;
        public IReadOnlyCollection<Crosscut> Crosscuts => Domain.Crosscuts;
        public IReadOnlyCollection<Damper> Dampers => Domain.Dampers;
        public IReadOnlyCollection<Fan> Fans => Domain.Fans;
        public IReadOnlyCollection<Person> Persons => Domain.Persons;
    }
}
