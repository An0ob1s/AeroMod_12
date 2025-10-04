using System.Collections.Generic;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Models.Visualization
{
    /// <summary>
    /// Контекст построения визуализации.
    /// </summary>
    public class SceneBuildContext
    {
        public IReadOnlyCollection<Node> Nodes { get; init; } = new List<Node>();
        public IReadOnlyCollection<Branch> Branches { get; init; } = new List<Branch>();
        public IReadOnlyCollection<Plast> Plasts { get; init; } = new List<Plast>();
        public IReadOnlyCollection<Fan> Fans { get; init; } = new List<Fan>();
        public IReadOnlyCollection<Damper> Dampers { get; init; } = new List<Damper>();
        public IReadOnlyCollection<Equipment> Equipments { get; init; } = new List<Equipment>();
        public IReadOnlyCollection<Sensor> Sensors { get; init; } = new List<Sensor>();
        public IReadOnlyCollection<Person> Persons { get; init; } = new List<Person>();
        public IReadOnlyCollection<Crosscut> Crosscuts { get; init; } = new List<Crosscut>();
        public IReadOnlyCollection<Mine> Mines { get; init; } = new List<Mine>();
    }
}
