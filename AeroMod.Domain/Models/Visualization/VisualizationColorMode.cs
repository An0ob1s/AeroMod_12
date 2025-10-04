namespace AeroMod.Domain.Models.Visualization
{
    /// <summary>
    /// Режим окраски элементов сцены.
    /// </summary>
    public enum VisualizationColorMode
    {
        [System.ComponentModel.DescriptionAttribute("Базовая")]
        Default,
        [System.ComponentModel.DescriptionAttribute("Давление")]
        Pressure,
        [System.ComponentModel.DescriptionAttribute("Скорость")]
        Velocity,
        [System.ComponentModel.DescriptionAttribute("Газы")]
        Gas,
        [System.ComponentModel.DescriptionAttribute("Температура")]
        Temperature,
        [System.ComponentModel.DescriptionAttribute("Метан")]
        Methane,
        [System.ComponentModel.DescriptionAttribute("Критические")]
        Critical
    }
}
