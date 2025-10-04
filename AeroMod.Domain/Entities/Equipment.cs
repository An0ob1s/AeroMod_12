using System.Collections.Generic;
using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Оборудование
    /// </summary>
    public class Equipment : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public string Name { get; set; } = string.Empty;
        public EquipmentCategory Category { get; set; }
        public Dictionary<string,double> Parameters { get; set; } = new();
        public double Resistance { get; set; } // Па·с²/м⁶
        public double OccupiedArea { get; set; } // м²
    }

    public enum EquipmentCategory
    {
        [Description("Конвейерное")]
        Conveyor,

        [Description("Электрооборудование")]
        Electric,

        [Description("Вентиляционное")]
        Ventilation,

        [Description("Безопасность")]
        Safety,

        [Description("Прочее")]
        Misc
    }
}
