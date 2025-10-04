namespace AeroMod.Domain.Entities
{
    /// <summary>Тип узла в вентиляционной сети</summary>
    public enum NodeType
    {
        Unknown = 0,
        Junction = 1,
        Entry = 2,
        Exit = 3,
        Refuge = 4
    }
}