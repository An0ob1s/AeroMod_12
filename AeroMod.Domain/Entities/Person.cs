namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Человек в шахте
    /// </summary>
    public class Person : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public int NodeId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Speed { get; set; } // м/с
        public PersonCondition Condition { get; set; }
        public double StrengthLevel { get; set; } // 0-100%
        public double SelfRescuerTime { get; set; } // мин
        public double LampTime { get; set; } // ч
        public double ReactionDelay { get; set; } // с
    }

    public enum PersonCondition { Норма, Паника, Отравление, Эвакуирован, Погиб }
}
