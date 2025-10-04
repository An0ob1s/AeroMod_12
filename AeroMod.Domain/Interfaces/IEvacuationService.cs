using System.Collections.Generic;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    public interface IEvacuationService
    {
        EvacuationResult CalculateEvacuationTime(Person person, Branch branch);
        List<EvacuationResult> CalculateGroupEvacuation(List<Person> people, Branch branch);
    }

    public class EvacuationResult
    {
        public bool Success { get; set; }
        public double Time { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
