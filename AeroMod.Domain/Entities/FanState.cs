using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>Состояние вентилятора</summary>
    public enum FanState
    {
        [Description("Неизвестно")]
        Unknown = 0,

        [Description("Работает")]
        Working = 1,

        [Description("Остановлен")]
        Stopped = 2,

        [Description("Резерв")]
        Reserve = 3
    }
}