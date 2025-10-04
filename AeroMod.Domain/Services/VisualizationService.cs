using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Models.Visualization;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Формирует агрегированные данные для 3D визуализации сети.
    /// </summary>
    public class VisualizationService
    {
        private const double Epsilon = 1e-6;

        private readonly struct NodeMetrics
        {
            public NodeMetrics(double velocity, double methane, double temperature, double oxygen, double co2)
            {
                Velocity = velocity;
                Methane = methane;
                Temperature = temperature;
                Oxygen = oxygen;
                CO2 = co2;
            }

            public double Velocity { get; }
            public double Methane { get; }
            public double Temperature { get; }
            public double Oxygen { get; }
            public double CO2 { get; }
        }

        public SceneSnapshot Build(SceneBuildContext context, SceneBuildOptions options)
        {
            var nodes = context.Nodes?.ToArray() ?? Array.Empty<Node>();
            var branches = context.Branches?.ToArray() ?? Array.Empty<Branch>();
            var fans = context.Fans?.ToArray() ?? Array.Empty<Fan>();
            var equipments = context.Equipments?.ToArray() ?? Array.Empty<Equipment>();
            var sensors = context.Sensors?.ToArray() ?? Array.Empty<Sensor>();
            var dampers = context.Dampers?.ToArray() ?? Array.Empty<Damper>();
            var crosscuts = context.Crosscuts?.ToArray() ?? Array.Empty<Crosscut>();
            var persons = context.Persons?.ToArray() ?? Array.Empty<Person>();

            var bounds = CalculateBounds(nodes, branches);
            var nodeMetrics = CalculateNodeMetrics(nodes, branches);
            var nodeStats = CalculateNodeStats(nodes, nodeMetrics);
            var branchStats = CalculateBranchStats(branches);

            var nodeVisuals = options.ShowNodes
                ? BuildNodeVisuals(nodes, nodeMetrics, nodeStats, options.SelectedEntityId)
                : Array.Empty<NodeVisual>();

            var branchVisuals = options.ShowBranches
                ? BuildBranchVisuals(branches, nodes, branchStats, options)
                : Array.Empty<BranchVisual>();

            var fanVisuals = options.ShowFans ? BuildFanVisuals(fans, nodes) : Array.Empty<FanVisual>();
            var equipmentVisuals = options.ShowEquipments ? BuildEquipmentVisuals(equipments) : Array.Empty<EquipmentVisual>();
            var sensorVisuals = options.ShowSensors ? BuildSensorVisuals(sensors) : Array.Empty<SensorVisual>();
            var damperVisuals = options.ShowDampers ? BuildDamperVisuals(dampers) : Array.Empty<DamperVisual>();
            var crosscutVisuals = options.ShowCrosscuts ? BuildCrosscutVisuals(crosscuts) : Array.Empty<CrosscutVisual>();
            var personVisuals = options.ShowPersons ? BuildPersonVisuals(persons, branches, nodes) : Array.Empty<PersonVisual>();

            var atmosphere = BuildAtmosphereSnapshot(branches, nodes, options, nodeStats, branchStats);

            return new SceneSnapshot(
                nodeVisuals,
                branchVisuals,
                fanVisuals,
                equipmentVisuals,
                sensorVisuals,
                damperVisuals,
                crosscutVisuals,
                personVisuals,
                atmosphere,
                bounds);
        }

        private static SceneBounds CalculateBounds(IEnumerable<Node> nodes, IEnumerable<Branch> branches)
        {
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            var hasPoints = false;

            foreach (var node in nodes)
            {
                var position = new Vector3((float)node.X, (float)node.Y, (float)node.Z);
                min = Vector3.Min(min, position);
                max = Vector3.Max(max, position);
                hasPoints = true;
            }

            var nodeMap = nodes.ToDictionary(n => n.Id, n => n);

            foreach (var branch in branches)
            {
                if (nodeMap.TryGetValue(branch.StartNodeId, out var start))
                {
                    var p = new Vector3((float)start.X, (float)start.Y, (float)start.Z);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    hasPoints = true;
                }

                if (nodeMap.TryGetValue(branch.EndNodeId, out var end))
                {
                    var p = new Vector3((float)end.X, (float)end.Y, (float)end.Z);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    hasPoints = true;
                }
            }

            if (!hasPoints)
                return new SceneBounds(Vector3.Zero, Vector3.Zero);

            return new SceneBounds(min, max);
        }

        private static Dictionary<int, NodeMetrics> CalculateNodeMetrics(IEnumerable<Node> nodes, IEnumerable<Branch> branches)
        {
            var lookup = nodes.ToDictionary(n => n.Id, _ => new List<Branch>());

            foreach (var branch in branches)
            {
                if (lookup.TryGetValue(branch.StartNodeId, out var startList))
                    startList.Add(branch);
                if (lookup.TryGetValue(branch.EndNodeId, out var endList))
                    endList.Add(branch);
            }

            double AverageOrDefault(IEnumerable<double> values, double fallback)
            {
                var filtered = values.Where(v => !double.IsNaN(v)).ToList();
                return filtered.Count == 0 ? fallback : filtered.Average();
            }

            var result = new Dictionary<int, NodeMetrics>();
            foreach (var node in nodes)
            {
                if (!lookup.TryGetValue(node.Id, out var list) || list.Count == 0)
                {
                    result[node.Id] = new NodeMetrics(0, 0, 20, 20.9, 0.03);
                    continue;
                }

                var velocity = AverageOrDefault(list.Select(b => b.AirVelocity), 0);
                var methane = AverageOrDefault(list.Select(b => b.MethanePercent), 0);
                var temperature = AverageOrDefault(list.Select(b => b.AirTemperature), 20);
                var oxygen = AverageOrDefault(list.Select(b => b.OxygenPercent), 20.9);
                var co2 = AverageOrDefault(list.Select(b => b.CO2Percent), 0.03);

                result[node.Id] = new NodeMetrics(velocity, methane, temperature, oxygen, co2);
            }

            return result;
        }

        private static (double PressureMin, double PressureMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax) CalculateNodeStats(IEnumerable<Node> nodes, IReadOnlyDictionary<int, NodeMetrics> metrics)
        {
            double pressureMin = double.MaxValue, pressureMax = double.MinValue;
            double temperatureMin = double.MaxValue, temperatureMax = double.MinValue;
            double gasMin = double.MaxValue, gasMax = double.MinValue;

            foreach (var node in nodes)
            {
                pressureMin = Math.Min(pressureMin, node.Pressure);
                pressureMax = Math.Max(pressureMax, node.Pressure);

                var metric = metrics.TryGetValue(node.Id, out var value) ? value : default;
                temperatureMin = Math.Min(temperatureMin, metric.Temperature);
                temperatureMax = Math.Max(temperatureMax, metric.Temperature);
                gasMin = Math.Min(gasMin, metric.Methane);
                gasMax = Math.Max(gasMax, metric.Methane);
            }

            if (pressureMin == double.MaxValue) pressureMin = 0;
            if (pressureMax == double.MinValue) pressureMax = 0;
            if (temperatureMin == double.MaxValue) temperatureMin = 0;
            if (temperatureMax == double.MinValue) temperatureMax = 0;
            if (gasMin == double.MaxValue) gasMin = 0;
            if (gasMax == double.MinValue) gasMax = 0;

            return (pressureMin, pressureMax, temperatureMin, temperatureMax, gasMin, gasMax);
        }

        private static (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) CalculateBranchStats(IEnumerable<Branch> branches)
        {
            double velocityMin = double.MaxValue, velocityMax = double.MinValue;
            double pressureMin = double.MaxValue, pressureMax = double.MinValue;
            double methaneMin = double.MaxValue, methaneMax = double.MinValue;
            double temperatureMin = double.MaxValue, temperatureMax = double.MinValue;
            double gasMin = double.MaxValue, gasMax = double.MinValue;
            double humidityMin = double.MaxValue, humidityMax = double.MinValue;

            foreach (var branch in branches)
            {
                velocityMin = Math.Min(velocityMin, branch.AirVelocity);
                velocityMax = Math.Max(velocityMax, branch.AirVelocity);

                var depression = Math.Abs(branch.Depression);
                pressureMin = Math.Min(pressureMin, depression);
                pressureMax = Math.Max(pressureMax, depression);

                methaneMin = Math.Min(methaneMin, branch.MethanePercent);
                methaneMax = Math.Max(methaneMax, branch.MethanePercent);

                temperatureMin = Math.Min(temperatureMin, branch.AirTemperature);
                temperatureMax = Math.Max(temperatureMax, branch.AirTemperature);

                var gas = Math.Max(branch.CO2Percent, branch.MethanePercent);
                gasMin = Math.Min(gasMin, gas);
                gasMax = Math.Max(gasMax, gas);

                humidityMin = Math.Min(humidityMin, branch.Humidity);
                humidityMax = Math.Max(humidityMax, branch.Humidity);
            }

            if (velocityMin == double.MaxValue) velocityMin = 0;
            if (velocityMax == double.MinValue) velocityMax = 1;
            if (pressureMin == double.MaxValue) pressureMin = 0;
            if (pressureMax == double.MinValue) pressureMax = 1;
            if (methaneMin == double.MaxValue) methaneMin = 0;
            if (methaneMax == double.MinValue) methaneMax = 1;
            if (temperatureMin == double.MaxValue) temperatureMin = 0;
            if (temperatureMax == double.MinValue) temperatureMax = 1;
            if (gasMin == double.MaxValue) gasMin = 0;
            if (gasMax == double.MinValue) gasMax = 1;
            if (humidityMin == double.MaxValue) humidityMin = 0;
            if (humidityMax == double.MinValue) humidityMax = 1;

            return (velocityMin, velocityMax, pressureMin, pressureMax, methaneMin, methaneMax, temperatureMin, temperatureMax, gasMin, gasMax, humidityMin, humidityMax);
        }

        private static IReadOnlyList<NodeVisual> BuildNodeVisuals(IReadOnlyCollection<Node> nodes, IReadOnlyDictionary<int, NodeMetrics> metrics, (double PressureMin, double PressureMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax) stats, int? selectedId)
        {
            if (nodes.Count == 0)
                return Array.Empty<NodeVisual>();

            return nodes.Select(node =>
            {
                metrics.TryGetValue(node.Id, out var metric);
                var position = new Vector3((float)node.X, (float)node.Y, (float)node.Z);
                var pressureNorm = Normalize(node.Pressure, stats.PressureMin, stats.PressureMax);
                var temperatureNorm = Normalize(metric.Temperature, stats.TemperatureMin, stats.TemperatureMax);
                var gasNorm = Normalize(metric.Methane, stats.GasMin, stats.GasMax);

                var tooltip = $"Узел {node.Id}\nТип: {node.Type}\nP={node.Pressure:F0} Па\nT≈{metric.Temperature:F1} °C\nCH₄≈{metric.Methane:F2} %";

                return new NodeVisual(
                    node.Id,
                    node.Type,
                    position,
                    node.Pressure,
                    metric.Velocity,
                    metric.Methane,
                    metric.Temperature,
                    metric.Oxygen,
                    metric.CO2,
                    tooltip,
                    selectedId == node.Id,
                    pressureNorm,
                    temperatureNorm,
                    gasNorm);
            }).ToArray();
        }

        private static IReadOnlyList<BranchVisual> BuildBranchVisuals(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) stats, SceneBuildOptions options)
        {
            if (branches.Count == 0)
                return Array.Empty<BranchVisual>();

            var nodeMap = nodes.ToDictionary(n => n.Id);

            return branches.Select(branch =>
            {
                var start = nodeMap.TryGetValue(branch.StartNodeId, out var startNode)
                    ? new Vector3((float)startNode.X, (float)startNode.Y, (float)startNode.Z)
                    : Vector3.Zero;
                var end = nodeMap.TryGetValue(branch.EndNodeId, out var endNode)
                    ? new Vector3((float)endNode.X, (float)endNode.Y, (float)endNode.Z)
                    : Vector3.Zero;

                var velocityNorm = Normalize(branch.AirVelocity, stats.VelocityMin, stats.VelocityMax);
                var pressureNorm = Normalize(Math.Abs(branch.Depression), stats.PressureMin, stats.PressureMax);
                var methaneNorm = Normalize(branch.MethanePercent, stats.MethaneMin, stats.MethaneMax);
                var temperatureNorm = Normalize(branch.AirTemperature, stats.TemperatureMin, stats.TemperatureMax);
                var gasNorm = Normalize(Math.Max(branch.CO2Percent, branch.MethanePercent), stats.GasMin, stats.GasMax);

                var tooltip = $"{branch.Name}\nL={branch.Length:F0} м, S={branch.CrossSectionArea:F1} м²\nV={branch.AirVelocity:F2} м/с, Qф={branch.QFact:F1} м³/с, Qр={branch.QCalc:F1} м³/с\nΔP={branch.Depression:F0} Па\nCH₄={branch.MethanePercent:F2} %, CO₂={branch.CO2Percent:F2} %, O₂={branch.OxygenPercent:F2} %\nT={branch.AirTemperature:F1} °C";

                var highlight = CalculateScenarioHighlight(branch, options.Scenario);

                return new BranchVisual(
                    branch.Id,
                    branch.StartNodeId,
                    branch.EndNodeId,
                    start,
                    end,
                    branch.Name,
                    branch.Length,
                    branch.CrossSectionArea,
                    branch.ResistanceCalc,
                    branch.AirVelocity,
                    branch.QFact,
                    branch.QCalc,
                    branch.MethanePercent,
                    branch.CO2Percent,
                    branch.OxygenPercent,
                    branch.AirTemperature,
                    branch.Depression,
                    branch.GasEmission,
                    branch.WaterFlow,
                    branch.State,
                    branch.IsReverseFlow,
                    tooltip,
                    branch.IsCritical,
                    velocityNorm,
                    pressureNorm,
                    methaneNorm,
                    temperatureNorm,
                    gasNorm,
                    highlight);
            }).ToArray();
        }

        private static ScenarioHighlight CalculateScenarioHighlight(Branch branch, ScenarioMode scenario)
        {
            return scenario switch
            {
                ScenarioMode.Fire => new ScenarioHighlight(branch.AirTemperature > 40, scenario, Normalize(branch.AirTemperature, 40, 80)),
                ScenarioMode.Flood => new ScenarioHighlight(branch.WaterFlow > 0.1, scenario, Normalize(branch.WaterFlow, 0.1, 3)),
                ScenarioMode.VentilationFailure => new ScenarioHighlight(Math.Abs(branch.AirVelocity) < 0.1, scenario, 1),
                ScenarioMode.Evacuation => new ScenarioHighlight(branch.Persons.Count > 0, scenario, 0.8),
                _ => new ScenarioHighlight(false, scenario, 0)
            };
        }

        private static IReadOnlyList<FanVisual> BuildFanVisuals(IReadOnlyCollection<Fan> fans, IReadOnlyCollection<Node> nodes)
        {
            if (fans.Count == 0)
                return Array.Empty<FanVisual>();

            return fans.Select(fan =>
            {
                var position = CalculatePositionWithFallback(fan.X, fan.Y, fan.Z, nodes);
                var isMain = fan.Type == FanType.Main;
                var isOperational = fan.State == Fan.FanState.On;
                var isReversed = fan.IsReversible && fan.RotationSpeed < 0;
                var tooltip = $"{fan.Name}\nСостояние: {fan.State}\nP={fan.Pressure:F0} Па, Q={fan.Capacity:F1} м³/с\nМощность={fan.Power:F0} кВт";

                return new FanVisual(
                    fan.Id,
                    fan.Name,
                    position,
                    fan.Type,
                    isMain,
                    isOperational,
                    isReversed,
                    fan.Pressure,
                    fan.Capacity,
                    fan.Power,
                    fan.State.ToString(),
                    tooltip);
            }).ToArray();
        }

        private static Vector3 CalculatePositionWithFallback(double x, double y, double z, IReadOnlyCollection<Node> nodes)
        {
            if (!double.IsNaN(x) && !double.IsNaN(y))
                return new Vector3((float)x, (float)y, (float)z);

            var node = nodes.FirstOrDefault();
            return node == null ? Vector3.Zero : new Vector3((float)node.X, (float)node.Y, (float)node.Z);
        }

        private static IReadOnlyList<EquipmentVisual> BuildEquipmentVisuals(IReadOnlyCollection<Equipment> equipments)
        {
            if (equipments.Count == 0)
                return Array.Empty<EquipmentVisual>();

            return equipments.Select(eq =>
            {
                var position = new Vector3((float)eq.X, (float)eq.Y, (float)eq.Z);
                var tooltip = $"{eq.Name}\nКатегория: {eq.Category}\nR={eq.Resistance:F2}";
                return new EquipmentVisual(eq.Id, eq.Name, position, eq.Category, tooltip);
            }).ToArray();
        }

        private static IReadOnlyList<SensorVisual> BuildSensorVisuals(IReadOnlyCollection<Sensor> sensors)
        {
            if (sensors.Count == 0)
                return Array.Empty<SensorVisual>();

            return sensors.Select(sensor =>
            {
                var status = sensor.Value >= sensor.AlarmThreshold && sensor.AlarmThreshold > 0
                    ? SensorVisualStatus.Alarm
                    : sensor.Value >= sensor.Threshold && sensor.Threshold > 0
                        ? SensorVisualStatus.Warning
                        : SensorVisualStatus.Normal;

                var tooltip = $"{sensor.Tag}\nТип: {sensor.Type}\nЗначение={sensor.Value:F2} {sensor.Units}\nПороги: {sensor.Threshold}/{sensor.AlarmThreshold}";

                return new SensorVisual(
                    sensor.Id,
                    sensor.Tag,
                    sensor.Type,
                    new Vector3((float)sensor.X, (float)sensor.Y, (float)sensor.Z),
                    sensor.Value,
                    sensor.Threshold,
                    sensor.AlarmThreshold,
                    status,
                    tooltip);
            }).ToArray();
        }

        private static IReadOnlyList<DamperVisual> BuildDamperVisuals(IReadOnlyCollection<Damper> dampers)
        {
            if (dampers.Count == 0)
                return Array.Empty<DamperVisual>();

            return dampers.Select(damper =>
            {
                var isClosed = damper.FailState == DamperFailState.Closed || damper.Type == DamperType.Closed;
                var thickness = isClosed ? 2.5 : 1.2;
                var tooltip = $"Перемычка {damper.Id}\nТип: {damper.Type}\nСостояние: {damper.FailState}";
                return new DamperVisual(
                    damper.Id,
                    new Vector3((float)damper.X, (float)damper.Y, (float)damper.Z),
                    damper.Type,
                    thickness,
                    isClosed,
                    tooltip);
            }).ToArray();
        }

        private static IReadOnlyList<CrosscutVisual> BuildCrosscutVisuals(IReadOnlyCollection<Crosscut> crosscuts)
        {
            if (crosscuts.Count == 0)
                return Array.Empty<CrosscutVisual>();

            return crosscuts.Select(crosscut =>
            {
                var tooltip = $"Перемычка {crosscut.Id}\nТолщина={crosscut.Thickness:F2} м";
                var isExplosionProof = crosscut.Thickness >= 0.8;
                return new CrosscutVisual(
                    crosscut.Id,
                    new Vector3((float)crosscut.X, (float)crosscut.Y, (float)crosscut.Z),
                    crosscut.Thickness,
                    isExplosionProof,
                    tooltip);
            }).ToArray();
        }

        private static IReadOnlyList<PersonVisual> BuildPersonVisuals(IReadOnlyCollection<Person> persons, IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes)
        {
            if (persons.Count == 0)
                return Array.Empty<PersonVisual>();

            var branchMap = branches.ToDictionary(b => b.Id);
            var nodeMap = nodes.ToDictionary(n => n.Id);

            return persons.Select(person =>
            {
                Vector3 position;
                if (nodeMap.TryGetValue(person.NodeId, out var node))
                {
                    position = new Vector3((float)node.X, (float)node.Y, (float)node.Z);
                }
                else if (branchMap.TryGetValue(person.BranchId, out var branch)
                         && nodeMap.TryGetValue(branch.StartNodeId, out var start)
                         && nodeMap.TryGetValue(branch.EndNodeId, out var end))
                {
                    position = Vector3.Lerp(
                        new Vector3((float)start.X, (float)start.Y, (float)start.Z),
                        new Vector3((float)end.X, (float)end.Y, (float)end.Z),
                        0.5f);
                }
                else
                {
                    position = new Vector3((float)person.X, (float)person.Y, (float)person.Z);
                }

                var state = person.Condition switch
                {
                    PersonCondition.Отравление => PersonState.Critical,
                    PersonCondition.Паника => PersonState.Tired,
                    PersonCondition.Погиб => PersonState.Critical,
                    _ => PersonState.Normal
                };

                if (person.SelfRescuerTime is > 0 and < 5)
                    state = PersonState.Critical;
                else if (person.SelfRescuerTime is >= 5 and < 20 && state == PersonState.Normal)
                    state = PersonState.Tired;

                var name = string.IsNullOrWhiteSpace(person.Name) ? "Шахтёр" : person.Name;
                var tooltip = $"{name}\nСостояние: {person.Condition}\nСкорость={person.Speed:F2} м/с\nСамоспасатель={person.SelfRescuerTime:F0} мин\nФонарь={person.LampTime:F1} ч";

                return new PersonVisual(
                    person.Id,
                    name,
                    position,
                    person.Speed,
                    person.SelfRescuerTime,
                    person.LampTime,
                    state,
                    tooltip);
            }).ToArray();
        }

        private static AtmosphereSnapshot BuildAtmosphereSnapshot(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, SceneBuildOptions options, (double PressureMin, double PressureMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax) nodeStats, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) branchStats)
        {
            var airflow = options.ShowAirflow ? BuildAirflowSegments(branches, nodes, options.BranchSamplingStep, branchStats) : Array.Empty<AirflowSegmentVisual>();
            var pressures = options.ShowPressureLayer ? BuildNodePressureVisuals(nodes, nodeStats) : Array.Empty<NodePressureVisual>();
            var temperatures = options.ShowTemperatureLayer ? BuildTemperatureVisuals(branches, nodes, branchStats) : Array.Empty<BranchTemperatureVisual>();
            var gases = options.ShowGasLayer ? BuildGasVisuals(branches, nodes, branchStats) : Array.Empty<GasVolumeVisual>();
            var humidity = options.ShowHumidityLayer ? BuildHumidityVisuals(branches, nodes, branchStats) : Array.Empty<HumidityFogVisual>();

            return new AtmosphereSnapshot(airflow, pressures, temperatures, gases, humidity);
        }

        private static IReadOnlyList<AirflowSegmentVisual> BuildAirflowSegments(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, double step, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) branchStats)
        {
            if (branches.Count == 0)
                return Array.Empty<AirflowSegmentVisual>();

            var nodeMap = nodes.ToDictionary(n => n.Id);
            var result = new List<AirflowSegmentVisual>();

            foreach (var branch in branches)
            {
                if (!nodeMap.TryGetValue(branch.StartNodeId, out var startNode) || !nodeMap.TryGetValue(branch.EndNodeId, out var endNode))
                    continue;

                var start = new Vector3((float)startNode.X, (float)startNode.Y, (float)startNode.Z);
                var end = new Vector3((float)endNode.X, (float)endNode.Y, (float)endNode.Z);

                var segments = Math.Max(1, (int)Math.Ceiling(branch.Length / Math.Max(step, 1)));
                for (var i = 0; i < segments; i++)
                {
                    var t0 = (float)i / segments;
                    var t1 = (float)(i + 1) / segments;
                    var p0 = Vector3.Lerp(start, end, t0);
                    var p1 = Vector3.Lerp(start, end, t1);
                    var velocityNorm = Normalize(branch.AirVelocity, branchStats.VelocityMin, branchStats.VelocityMax);
                    result.Add(new AirflowSegmentVisual(p0, p1, branch.AirVelocity, velocityNorm));
                }
            }

            return result;
        }

        private static IReadOnlyList<NodePressureVisual> BuildNodePressureVisuals(IReadOnlyCollection<Node> nodes, (double PressureMin, double PressureMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax) nodeStats)
        {
            if (nodes.Count == 0)
                return Array.Empty<NodePressureVisual>();

            return nodes.Select(node => new NodePressureVisual(
                node.Id,
                new Vector3((float)node.X, (float)node.Y, (float)node.Z),
                node.Pressure,
                Normalize(node.Pressure, nodeStats.PressureMin, nodeStats.PressureMax))).ToArray();
        }

        private static IReadOnlyList<BranchTemperatureVisual> BuildTemperatureVisuals(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) branchStats)
        {
            if (branches.Count == 0)
                return Array.Empty<BranchTemperatureVisual>();

            var nodeMap = nodes.ToDictionary(n => n.Id);
            return branches.Select(branch =>
            {
                var start = nodeMap.TryGetValue(branch.StartNodeId, out var startNode)
                    ? new Vector3((float)startNode.X, (float)startNode.Y, (float)startNode.Z)
                    : Vector3.Zero;
                var end = nodeMap.TryGetValue(branch.EndNodeId, out var endNode)
                    ? new Vector3((float)endNode.X, (float)endNode.Y, (float)endNode.Z)
                    : Vector3.Zero;
                return new BranchTemperatureVisual(
                    branch.Id,
                    start,
                    end,
                    branch.AirTemperature,
                    Normalize(branch.AirTemperature, branchStats.TemperatureMin, branchStats.TemperatureMax));
            }).ToArray();
        }

        private static IReadOnlyList<GasVolumeVisual> BuildGasVisuals(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) branchStats)
        {
            if (branches.Count == 0)
                return Array.Empty<GasVolumeVisual>();

            var nodeMap = nodes.ToDictionary(n => n.Id);
            return branches.Select(branch =>
            {
                var start = nodeMap.TryGetValue(branch.StartNodeId, out var startNode)
                    ? new Vector3((float)startNode.X, (float)startNode.Y, (float)startNode.Z)
                    : Vector3.Zero;
                var end = nodeMap.TryGetValue(branch.EndNodeId, out var endNode)
                    ? new Vector3((float)endNode.X, (float)endNode.Y, (float)endNode.Z)
                    : Vector3.Zero;
                var center = Vector3.Lerp(start, end, 0.5f);
                var concentration = Math.Max(branch.MethanePercent, branch.CO2Percent);
                return new GasVolumeVisual(branch.Id, center, concentration, Normalize(concentration, branchStats.GasMin, branchStats.GasMax));
            }).ToArray();
        }

        private static IReadOnlyList<HumidityFogVisual> BuildHumidityVisuals(IReadOnlyCollection<Branch> branches, IReadOnlyCollection<Node> nodes, (double VelocityMin, double VelocityMax, double PressureMin, double PressureMax, double MethaneMin, double MethaneMax, double TemperatureMin, double TemperatureMax, double GasMin, double GasMax, double HumidityMin, double HumidityMax) branchStats)
        {
            if (branches.Count == 0)
                return Array.Empty<HumidityFogVisual>();

            var nodeMap = nodes.ToDictionary(n => n.Id);
            return branches.Select(branch =>
            {
                var start = nodeMap.TryGetValue(branch.StartNodeId, out var startNode)
                    ? new Vector3((float)startNode.X, (float)startNode.Y, (float)startNode.Z)
                    : Vector3.Zero;
                var end = nodeMap.TryGetValue(branch.EndNodeId, out var endNode)
                    ? new Vector3((float)endNode.X, (float)endNode.Y, (float)endNode.Z)
                    : Vector3.Zero;
                return new HumidityFogVisual(branch.Id, start, end, branch.Humidity, Normalize(branch.Humidity, branchStats.HumidityMin, branchStats.HumidityMax));
            }).ToArray();
        }

        private static double Normalize(double value, double min, double max)
        {
            if (double.IsNaN(value))
                return 0;

            var range = max - min;
            if (Math.Abs(range) < Epsilon)
                return 0.5;

            return Math.Clamp((value - min) / range, 0, 1);
        }
    }
}

