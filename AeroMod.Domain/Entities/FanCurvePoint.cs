namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Точка характеристики вентилятора ΔP(Q).
    /// Flow задаётся в м³/с, Pressure — в Па.
    /// </summary>
    public class FanCurvePoint
    {
        public double Flow { get; set; }
        public double Pressure { get; set; }
    }
}
