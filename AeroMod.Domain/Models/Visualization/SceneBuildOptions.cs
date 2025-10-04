using System;

namespace AeroMod.Domain.Models.Visualization
{
    /// <summary>
    /// Параметры построения снимка 3D-сцены.
    /// </summary>
    public class SceneBuildOptions
    {
        public VisualizationColorMode ColorMode { get; init; } = VisualizationColorMode.Default;
        public ScenarioMode Scenario { get; init; } = ScenarioMode.Normal;

        public bool ShowNodes { get; init; } = true;
        public bool ShowBranches { get; init; } = true;
        public bool ShowFans { get; init; } = true;
        public bool ShowSensors { get; init; } = true;
        public bool ShowEquipments { get; init; } = true;
        public bool ShowDampers { get; init; } = true;
        public bool ShowCrosscuts { get; init; } = true;
        public bool ShowPersons { get; init; } = true;

        public bool ShowAirflow { get; init; } = true;
        public bool ShowPressureLayer { get; init; } = true;
        public bool ShowTemperatureLayer { get; init; } = true;
        public bool ShowGasLayer { get; init; } = true;
        public bool ShowHumidityLayer { get; init; } = true;

        public int? SelectedEntityId { get; init; }

        public double BranchSamplingStep { get; init; } = 30.0;
        public TimeSpan AnimationTime { get; init; } = TimeSpan.Zero;
    }
}
