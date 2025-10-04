using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>Тип регулировочной заслонки</summary>
    public enum DamperType
    {
        [Description("Неизвестная")]
        Unknown = 0,

        [Description("Открытая")]
        Open = 1,

        [Description("Закрытая")]
        Closed = 2,

        [Description("Регулируемая")]
        Regulator = 3
    }
}