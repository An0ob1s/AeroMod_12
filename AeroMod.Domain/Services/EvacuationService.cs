using System;
using System.Collections.Generic;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Сервис расчёта эвакуации людей из шахты
    /// </summary>
    public class EvacuationService : IEvacuationService
    {
        /// <summary>
        /// Рассчитать время эвакуации для одного человека по ветви
        /// </summary>
        public EvacuationResult CalculateEvacuationTime(Person person, Branch branch)
        {
            if (person == null)
                throw new ArgumentNullException(nameof(person));
            if (branch == null)
                throw new ArgumentNullException(nameof(branch));

            double effectiveSpeed = person.Speed * (person.StrengthLevel / 100.0);
            if (effectiveSpeed <= 0)
            {
                return new EvacuationResult { Success = false, Message = "Скорость = 0" };
            }

            double travelTime = branch.Length / effectiveSpeed;
            double totalTime = travelTime + person.ReactionDelay;

            if (totalTime > person.SelfRescuerTime)
                return new EvacuationResult { Success = false, Time = totalTime, Message = "Не хватило времени самоспасателя" };

            if (totalTime > person.LampTime * 60)
                return new EvacuationResult { Success = false, Time = totalTime, Message = "Не хватило времени работы лампы" };

            return new EvacuationResult { Success = true, Time = totalTime, Message = "Эвакуация успешна" };
        }

        /// <summary>
        /// Рассчитать эвакуацию группы людей по ветви
        /// </summary>
        public List<EvacuationResult> CalculateGroupEvacuation(List<Person> people, Branch branch)
        {
            var results = new List<EvacuationResult>();
            foreach (var person in people)
            {
                results.Add(CalculateEvacuationTime(person, branch));
            }
            return results;
        }

        // Дополнительные перегрузки (не входят в интерфейс, но полезны для расчётов)

        public EvacuationResult CalculateEvacuationTime(Person person, double routeLength)
        {
            var branch = new Branch { Length = routeLength };
            return CalculateEvacuationTime(person, branch);
        }

        public List<EvacuationResult> CalculateGroupEvacuation(List<Person> people, double routeLength)
        {
            var branch = new Branch { Length = routeLength };
            return CalculateGroupEvacuation(people, branch);
        }
    }
}
