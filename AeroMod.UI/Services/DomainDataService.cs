using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.Services
{
    /// <summary>Сервис генерации/загрузки данных</summary>
    public class DomainDataService
    {
        private readonly Random _rnd = new Random(42);

// Счётчики идентификаторов (1..100000)
private int _mineId = 0, _plastId = 0, _nodeId = 0, _branchId = 0, _fanId = 0, _equipmentId = 0, _sensorId = 0, _personId = 0, _damperId = 0, _crosscutId = 0, _refugeId = 0, _pumpId = 0, _sumpId = 0, _boreholeId = 0, _degasPipeId = 0;
private static int Next(ref int counter) { counter = (counter % 100000) + 1; return counter; }

        private int _branchNameCounter = 0;

        public void LoadDemo(
            ObservableCollection<Mine> mines,
            ObservableCollection<Plast> plasts,
            ObservableCollection<Branch> branches,
            ObservableCollection<Node> nodes,
            ObservableCollection<Fan> fans,
            ObservableCollection<Damper> dampers,
            ObservableCollection<Equipment> equipments,
            ObservableCollection<Sensor> sensors,
            ObservableCollection<Person> persons,
            ObservableCollection<Crosscut> crosscuts)
        {
            var mine = new Mine { Id = Next(ref _mineId), Name = "Шахта №1", Location = "Регион" };
            mines.Add(mine);

            var plast = new Plast { Id = Next(ref _plastId), Name = "Пласт А" };
            plasts.Add(plast);
            mine.Plasts.Add(plast);

            // Узлы
            for (int i = 0; i < 15; i++)
            {
                nodes.Add(new Node
                {
                    Id = Next(ref _nodeId),
                    X = _rnd.Next(20, 800),
                    Y = _rnd.Next(20, 600),
                    Z = _rnd.Next(0, 50)
                });
            }

            // Ветви
            for (int i = 0; i < 12; i++)
            {
                var n1 = nodes[_rnd.Next(nodes.Count)];
                var n2 = nodes[_rnd.Next(nodes.Count)];
                var area = _rnd.Next(10, 50);
                var width = Math.Sqrt(area);
                var height = Math.Max(area / Math.Max(width, 1.0), 1.0);
                var perimeter = 2 * (width + height);
                var hydraulic = 4 * area / Math.Max(perimeter, 1.0);

                var b = new Branch
                {
                    Id = Next(ref _branchId),
                    PlastId = plast.Id,
                    StartNodeId = n1.Id,
                    EndNodeId = n2.Id,
                    Name = $"Выработка {i+1}",
                    Length = _rnd.Next(50, 600),
                    CrossSectionArea = area,
                    CrossSectionWidth = Math.Round(width, 2),
                    CrossSectionHeight = Math.Round(height, 2),
                    Perimeter = Math.Round(perimeter, 2),
                    CalculatedPerimeter = Math.Round(perimeter, 2),
                    HydraulicDiameter = Math.Round(hydraulic, 3),
                    Geology = GeologyType.Смешанная,
                    SupportType = (SupportType)_rnd.Next(Enum.GetValues(typeof(SupportType)).Length),
                    Shape = (BranchShape)_rnd.Next(0, Enum.GetValues(typeof(BranchShape)).Length),
                    Category = BranchCategory.Подготовительная,
                    State = BranchState.Действующая,
                    Roughness = 1.5,
                    GasEmission = Math.Round(_rnd.NextDouble()*2.5,2)
                };
                branches.Add(b);
                plast.Branches.Add(b);

                AttachBranchNodes(b, n1, n2);
            }

            // Прочие сущности
            for (int i = 0; i < 4; i++)
            {
                var fanPoint = GetRandomBranchPoint(branches, nodes);
                var fan = new Fan
                {
                    Id = Next(ref _fanId),
                    Name = $"Вентилятор {i + 1}",
                    Efficiency = 75,
                    Type = i == 0 ? FanType.Main : FanType.Auxiliary,
                    BranchId = fanPoint.Branch?.Id,
                    X = fanPoint.X,
                    Y = fanPoint.Y,
                    Z = fanPoint.Z,
                    Pressure = 800 + _rnd.NextDouble() * 200,
                    Capacity = 50 + _rnd.NextDouble() * 30
                };
                fans.Add(fan);
                fanPoint.Branch?.Fans.Add(fan);

                var eqPoint = GetRandomBranchPoint(branches, nodes);
                var eq = new Equipment
                {
                    Id = Next(ref _equipmentId),
                    Name = $"Оборудование {i + 1}",
                    BranchId = eqPoint.Branch?.Id ?? 0,
                    X = eqPoint.X,
                    Y = eqPoint.Y,
                    Z = eqPoint.Z,
                    Category = EquipmentCategory.Misc
                };
                equipments.Add(eq);
                eqPoint.Branch?.Equipments.Add(eq);

                var sensorPoint = GetRandomBranchPoint(branches, nodes);
                var sensor = new Sensor
                {
                    Id = Next(ref _sensorId),
                    Tag = $"Датчик {i + 1}",
                    Type = SensorType.CH4,
                    Value = _rnd.NextDouble() * 100,
                    Units = "ppm",
                    BranchId = sensorPoint.Branch?.Id ?? 0,
                    X = sensorPoint.X,
                    Y = sensorPoint.Y,
                    Z = sensorPoint.Z,
                    AlarmThreshold = 60,
                    Threshold = 40
                };
                sensors.Add(sensor);
                sensorPoint.Branch?.Sensors.Add(sensor);

                persons.Add(new Person { Id = Next(ref _personId), Speed = _rnd.NextDouble() * 1.5 });

                var damperPoint = GetRandomBranchPoint(branches, nodes);
                var damperBranch = damperPoint.Branch ?? branches[_rnd.Next(branches.Count)];
                var ratio = damperPoint.Branch is null ? _rnd.NextDouble() : damperPoint.Ratio;
                var startNode = nodes.FirstOrDefault(n => n.Id == damperBranch.StartNodeId);
                var endNode = nodes.FirstOrDefault(n => n.Id == damperBranch.EndNodeId);
                var damperX = damperPoint.Branch is null && startNode != null && endNode != null
                    ? startNode.X + (endNode.X - startNode.X) * ratio
                    : damperPoint.X;
                var damperY = damperPoint.Branch is null && startNode != null && endNode != null
                    ? startNode.Y + (endNode.Y - startNode.Y) * ratio
                    : damperPoint.Y;
                var damperZ = damperPoint.Branch is null && startNode != null && endNode != null
                    ? startNode.Z + (endNode.Z - startNode.Z) * ratio
                    : damperPoint.Z;
                var damper = new Damper
                {
                    Id = Next(ref _damperId),
                    BranchId = damperBranch.Id,
                    X = damperX,
                    Y = damperY,
                    Z = damperZ,
                    Type = (DamperType)_rnd.Next(Enum.GetValues(typeof(DamperType)).Length),
                    Position = damperBranch.Length > 0 ? damperBranch.Length * ratio : 0,
                    Kv = 0.8 + _rnd.NextDouble() * 0.4,
                    ActuationTime = 5 + _rnd.NextDouble() * 10,
                    FailState = (DamperFailState)_rnd.Next(Enum.GetValues(typeof(DamperFailState)).Length),
                    Opening = 0.7 + _rnd.NextDouble() * 0.3
                };
                dampers.Add(damper);
                damperBranch.Dampers.Add(damper);

                var crosscutPoint = GetRandomBranchPoint(branches, nodes);
                var crosscut = new Crosscut
                {
                    Id = Next(ref _crosscutId),
                    Thickness = 0.5,
                    BranchId = crosscutPoint.Branch?.Id ?? 0,
                    X = crosscutPoint.X,
                    Y = crosscutPoint.Y,
                    Z = crosscutPoint.Z
                };
                crosscuts.Add(crosscut);
            }
        }

        public Branch CreateBranch(System.Collections.Generic.List<Node> nodes, IEnumerable<int>? occupiedBranchIds = null)
        {
            var n1 = nodes.Count > 0 ? nodes[_rnd.Next(nodes.Count)].Id : 0;
            var n2 = nodes.Count > 1 ? nodes[_rnd.Next(nodes.Count)].Id : 0;

            return CreateBranch(n1, n2, occupiedBranchIds);
        }

        public Branch CreateBranch(int startNodeId, int endNodeId, IEnumerable<int>? occupiedBranchIds = null)
        {
            var id = GenerateBranchId(occupiedBranchIds);
            _branchNameCounter++;
            var area = _rnd.Next(10, 40);
            var width = Math.Sqrt(area);
            var height = Math.Max(area / Math.Max(width, 1.0), 1.0);
            var perimeter = 2 * (width + height);
            var hydraulic = 4 * area / Math.Max(perimeter, 1.0);

            return new Branch
            {
                Id = id,
                Name = $"Выработка {_branchNameCounter}",
                StartNodeId = startNodeId,
                EndNodeId = endNodeId,
                Length = _rnd.Next(50, 200),
                CrossSectionArea = area,
                CrossSectionWidth = Math.Round(width, 2),
                CrossSectionHeight = Math.Round(height, 2),
                Perimeter = Math.Round(perimeter, 2),
                CalculatedPerimeter = Math.Round(perimeter, 2),
                HydraulicDiameter = Math.Round(hydraulic, 3),
                Roughness = 1.5,
                GasEmission = Math.Round(_rnd.NextDouble() * 3.0, 2),
                State = BranchState.Действующая
            };
        }

        private int GenerateBranchId(IEnumerable<int>? occupiedBranchIds)
        {
            if (occupiedBranchIds == null)
                return Next(ref _branchId);

            var used = occupiedBranchIds
                .Where(id => id > 0)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            var candidate = 1;
            foreach (var id in used)
            {
                if (id == candidate)
                    candidate++;
                else if (id > candidate)
                    break;
            }

            _branchId = Math.Max(_branchId, candidate);
            return candidate;
        }

        public Node CreateNode() => CreateNode(_rnd.Next(0, 800), _rnd.Next(0, 600), 0);

        public Node CreateNode(double x, double y, double z = 0)
        {
            return new Node
            {
                Id = Next(ref _nodeId),
                X = x,
                Y = y,
                Z = z
            };
        }

        public void UpdateNodePosition(Node node, double x, double y)
        {
            if (node == null) return;
            node.X = x;
            node.Y = y;
        }
        public Fan CreateFan() => new Fan { Id = Next(ref _fanId), Name = "Новый вентилятор", Type = FanType.Auxiliary, X = 0, Y = 0, Z = 0 };

        public Equipment CreateEquipment() => new Equipment { Id = Next(ref _equipmentId), Name = "Оборудование", Category = EquipmentCategory.Misc, X = 0, Y = 0, Z = 0 };

        public Damper CreateDamper() => new Damper
        {
            Id = Next(ref _damperId),
            BranchId = 0,
            Type = DamperType.Unknown,
            FailState = DamperFailState.Unknown,
            X = 0,
            Y = 0,
            Z = 0,
            Kv = 1,
            Position = 0,
            ActuationTime = 5,
            Opening = 1.0
        };

        public Person CreatePerson() => new Person
        {
            Id = Next(ref _personId),
            Name = "Работник",
            BranchId = 0,
            NodeId = 0,
            Speed = 1.0,
            StrengthLevel = 50,
            Condition = PersonCondition.Норма,
            X = 0,
            Y = 0,
            Z = 0,
            SelfRescuerTime = 60,
            LampTime = 8,
            ReactionDelay = 5
        };

        public Sensor CreateSensor() => new Sensor
        {
            Id = Next(ref _sensorId),
            Tag = "Датчик",
            Type = SensorType.CH4,
            Value = _rnd.NextDouble() * 100,
            Units = "ppm",
            X = 0,
            Y = 0,
            Z = 0,
            Threshold = 40,
            AlarmThreshold = 60
        };

        private void AttachBranchNodes(Branch branch, Node start, Node end)
        {
            if (!branch.Nodes.Contains(start))
                branch.Nodes.Add(start);
            if (!branch.Nodes.Contains(end))
                branch.Nodes.Add(end);
        }

        private (Branch? Branch, double X, double Y, double Z, double Ratio) GetRandomBranchPoint(ObservableCollection<Branch> branches, ObservableCollection<Node> nodes)
        {
            if (branches.Count == 0 || nodes.Count == 0)
                return (null, 0, 0, 0, 0);

            var branch = branches[_rnd.Next(branches.Count)];
            var start = nodes.FirstOrDefault(n => n.Id == branch.StartNodeId);
            var end = nodes.FirstOrDefault(n => n.Id == branch.EndNodeId);
            if (start == null || end == null)
                return (branch, 0, 0, 0, 0);

            var ratio = _rnd.NextDouble();
            var x = start.X + (end.X - start.X) * ratio;
            var y = start.Y + (end.Y - start.Y) * ratio;
            var z = start.Z + (end.Z - start.Z) * ratio;
            return (branch, x, y, z, ratio);
        }
    }
}
