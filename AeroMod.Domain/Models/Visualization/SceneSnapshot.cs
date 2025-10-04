using System.Collections.Generic;
using System.Numerics;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Models.Visualization
{
    /// <summary>
    /// Снимок данных для построения 3D сцены.
    /// </summary>
    public class SceneSnapshot
    {
        public SceneSnapshot(
            IReadOnlyList<NodeVisual> nodes,
            IReadOnlyList<BranchVisual> branches,
            IReadOnlyList<FanVisual> fans,
            IReadOnlyList<EquipmentVisual> equipments,
            IReadOnlyList<SensorVisual> sensors,
            IReadOnlyList<DamperVisual> dampers,
            IReadOnlyList<CrosscutVisual> crosscuts,
            IReadOnlyList<PersonVisual> persons,
            AtmosphereSnapshot atmosphere,
            SceneBounds bounds)
        {
            Nodes = nodes;
            Branches = branches;
            Fans = fans;
            Equipments = equipments;
            Sensors = sensors;
            Dampers = dampers;
            Crosscuts = crosscuts;
            Persons = persons;
            Atmosphere = atmosphere;
            Bounds = bounds;
        }

        public IReadOnlyList<NodeVisual> Nodes { get; }
        public IReadOnlyList<BranchVisual> Branches { get; }
        public IReadOnlyList<FanVisual> Fans { get; }
        public IReadOnlyList<EquipmentVisual> Equipments { get; }
        public IReadOnlyList<SensorVisual> Sensors { get; }
        public IReadOnlyList<DamperVisual> Dampers { get; }
        public IReadOnlyList<CrosscutVisual> Crosscuts { get; }
        public IReadOnlyList<PersonVisual> Persons { get; }
        public AtmosphereSnapshot Atmosphere { get; }
        public SceneBounds Bounds { get; }
    }

    public record SceneBounds(Vector3 Min, Vector3 Max);

    public record NodeVisual(
        int Id,
        Node.NodeType Type,
        Vector3 Position,
        double Pressure,
        double AirVelocity,
        double MethanePercent,
        double Temperature,
        double OxygenPercent,
        double CO2Percent,
        string Tooltip,
        bool IsSelected,
        double PressureNormalized,
        double TemperatureNormalized,
        double GasNormalized);

    public record BranchVisual(
        int Id,
        int StartNodeId,
        int EndNodeId,
        Vector3 Start,
        Vector3 End,
        string Name,
        double Length,
        double CrossSection,
        double Resistance,
        double Velocity,
        double QFact,
        double QCalc,
        double MethanePercent,
        double CO2Percent,
        double OxygenPercent,
        double Temperature,
        double Depression,
        double GasEmission,
        double WaterFlow,
        BranchState State,
        bool IsReverseFlow,
        string Tooltip,
        bool IsCritical,
        double VelocityNormalized,
        double PressureNormalized,
        double MethaneNormalized,
        double TemperatureNormalized,
        double GasNormalized,
        ScenarioHighlight Scenario);

    public record ScenarioHighlight(bool IsActive, ScenarioMode Scenario, double Intensity);

    public record FanVisual(
        int Id,
        string Name,
        Vector3 Position,
        FanType Type,
        bool IsMain,
        bool IsOperational,
        bool IsReversed,
        double Pressure,
        double Capacity,
        double Power,
        string Mode,
        string Tooltip);

    public record EquipmentVisual(
        int Id,
        string Name,
        Vector3 Position,
        EquipmentCategory Category,
        string Tooltip);

    public enum SensorVisualStatus
    {
        Normal,
        Warning,
        Alarm
    }

    public record SensorVisual(
        int Id,
        string Tag,
        SensorType Type,
        Vector3 Position,
        double Value,
        double Threshold,
        double AlarmThreshold,
        SensorVisualStatus Status,
        string Tooltip);

    public record DamperVisual(
        int Id,
        Vector3 Position,
        DamperType Type,
        double Thickness,
        bool IsExplosionProof,
        string Tooltip);

    public record CrosscutVisual(
        int Id,
        Vector3 Position,
        double Thickness,
        bool IsExplosionProof,
        string Tooltip);

    public enum PersonState
    {
        Normal,
        Tired,
        Critical
    }

    public record PersonVisual(
        int Id,
        string Name,
        Vector3 Position,
        double Speed,
        double RemainingOxygen,
        double RemainingLampTime,
        PersonState State,
        string Tooltip);

    public record AtmosphereSnapshot(
        IReadOnlyList<AirflowSegmentVisual> Airflow,
        IReadOnlyList<NodePressureVisual> NodePressures,
        IReadOnlyList<BranchTemperatureVisual> Temperatures,
        IReadOnlyList<GasVolumeVisual> GasVolumes,
        IReadOnlyList<HumidityFogVisual> HumidityZones);

    public record AirflowSegmentVisual(Vector3 Start, Vector3 End, double Velocity, double NormalizedVelocity);
    public record NodePressureVisual(int NodeId, Vector3 Position, double Pressure, double NormalizedPressure);
    public record BranchTemperatureVisual(int BranchId, Vector3 Start, Vector3 End, double Temperature, double NormalizedTemperature);
    public record GasVolumeVisual(int BranchId, Vector3 Center, double Concentration, double NormalizedConcentration);
    public record HumidityFogVisual(int BranchId, Vector3 Start, Vector3 End, double Humidity, double NormalizedHumidity);
}
