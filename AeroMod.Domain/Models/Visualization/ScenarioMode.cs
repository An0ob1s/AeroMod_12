namespace AeroMod.Domain.Models.Visualization
{
    /// <summary>
    /// Сценарии отображения для 3D сцены.
    /// </summary>
    public enum ScenarioMode
    {
        [System.ComponentModel.DescriptionAttribute("Норма")]
        Normal,
        [System.ComponentModel.DescriptionAttribute("Пожар")]
        Fire,
        [System.ComponentModel.DescriptionAttribute("Затопление")]
        Flood,
        [System.ComponentModel.DescriptionAttribute("Отказ вентиляции")]
        VentilationFailure,
        [System.ComponentModel.DescriptionAttribute("Эвакуация")]
        Evacuation
    }
}
