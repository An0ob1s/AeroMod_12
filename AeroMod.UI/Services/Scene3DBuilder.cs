using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Models.Visualization;
using HelixToolkit.Wpf;

namespace AeroMod.UI.Services
{
    public class Scene3DBuilder
    {
        private const double NodeSize = 4.0;
        private const double SensorSize = 3.0;
        private const double EquipmentSize = 6.0;
        private const double PersonHeight = 8.0;

        public Scene3DModel Build(SceneSnapshot snapshot, VisualizationColorMode colorMode)
        {
            var root = new Model3DGroup();
            var metadata = new Dictionary<Model3D, SceneElementInfo>();
            var labels = new List<BillboardLabel3D>();

            AddLights(root);

            foreach (var branch in snapshot.Branches)
                AddBranch(root, metadata, labels, branch, colorMode);

            foreach (var node in snapshot.Nodes)
                AddNode(root, metadata, labels, node, colorMode);

            foreach (var fan in snapshot.Fans)
                AddFan(root, metadata, labels, fan);

            foreach (var eq in snapshot.Equipments)
                AddEquipment(root, metadata, labels, eq);

            foreach (var sensor in snapshot.Sensors)
                AddSensor(root, metadata, labels, sensor);

            foreach (var damper in snapshot.Dampers)
                AddDamper(root, metadata, labels, damper);

            foreach (var crosscut in snapshot.Crosscuts)
                AddCrosscut(root, metadata, labels, crosscut);

            foreach (var person in snapshot.Persons)
                AddPerson(root, metadata, labels, person);

            AddAtmosphere(root, metadata, snapshot.Atmosphere);

            var bounds = ToRect3D(snapshot.Bounds);
            return new Scene3DModel(root, metadata, bounds, labels);
        }

        private static void AddLights(Model3DGroup root)
        {
            root.Children.Add(new AmbientLight(Color.FromRgb(80, 80, 80)));
            root.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-0.7, -1.2, -0.8)));
            root.Children.Add(new DirectionalLight(Color.FromRgb(200, 200, 220), new Vector3D(0.6, 1.0, 0.4)));
        }

        private void AddBranch(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, BranchVisual branch, VisualizationColorMode colorMode)
        {
            var mesh = new MeshBuilder();
            var outerRadius = Math.Max(1.2, Math.Sqrt(Math.Max(branch.CrossSection, 4) / Math.PI));
            var innerRadius = Math.Max(outerRadius - 1.2, outerRadius * 0.45);
            var start = ToPoint3D(branch.Start);
            var end = ToPoint3D(branch.End);
            mesh.AddPipe(start, end, innerRadius, outerRadius, 32);
            var geometry = mesh.ToMesh(true);

            var color = EvaluateBranchColor(branch, colorMode);
            if (branch.State == BranchState.Заглушена)
                color = Color.Multiply(color, 0.5f);

            var model = CreateModel(geometry, color, 0.4, transparent: true);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Branch, branch.Id, branch.Tooltip, color);

            if (branch.Scenario.IsActive)
            {
                var center = Lerp(start, end, 0.5);
                var labelText = branch.Scenario.Scenario switch
                {
                    ScenarioMode.Fire => "Пожар",
                    ScenarioMode.Flood => "Затопление",
                    ScenarioMode.VentilationFailure => "Воздушный провал",
                    ScenarioMode.Evacuation => "Эвакуация",
                    _ => ""
                };
                if (!string.IsNullOrWhiteSpace(labelText))
                {
                    labels.Add(new BillboardLabel3D(center, labelText, Colors.Red));
                }
            }
        }

        private void AddNode(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, NodeVisual node, VisualizationColorMode colorMode)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(ToPoint3D(node.Position), NodeSize, NodeSize, NodeSize);
            var geometry = mesh.ToMesh(true);

            var baseColor = EvaluateNodeColor(node, colorMode);
            if (node.IsSelected)
                baseColor = Colors.Gold;

            var model = CreateModel(geometry, baseColor, 0.8);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Node, node.Id, node.Tooltip, baseColor);
            labels.Add(new BillboardLabel3D(ToPoint3D(node.Position + new System.Numerics.Vector3(0, 0, (float)(NodeSize * 1.2))), node.Id.ToString(), baseColor));
        }

        private void AddFan(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, FanVisual fan)
        {
            var mesh = new MeshBuilder();
            var center = ToPoint3D(fan.Position);
            mesh.AddCylinder(center, new Point3D(center.X, center.Y, center.Z + 6), 4, 20);
            for (int i = 0; i < 4; i++)
            {
                var angle = i * Math.PI / 2.0;
                var normal = new Vector3D(Math.Cos(angle), Math.Sin(angle), 0);
                var bladeCenter = new Point3D(center.X + normal.X * 2.2, center.Y + normal.Y * 2.2, center.Z + 3);
                mesh.AddBox(bladeCenter, 1.0, 4.0, 0.4);
            }

            var geometry = mesh.ToMesh(true);

            var color = fan switch
            {
                { IsMain: true, IsOperational: true } => Colors.LimeGreen,
                { IsOperational: true } => Colors.SteelBlue,
                { IsReversed: true } => Colors.DeepSkyBlue,
                { IsOperational: false } => Colors.Gray,
                _ => Colors.Gray
            };
            if (!fan.IsOperational && fan.Mode == Fan.FanState.Fault.ToString())
                color = Colors.Red;

            var model = CreateModel(geometry, color, 0.6);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Fan, fan.Id, fan.Tooltip, color);
            labels.Add(new BillboardLabel3D(center, fan.Name, color));
        }

        private void AddEquipment(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, EquipmentVisual equipment)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(ToPoint3D(equipment.Position), EquipmentSize, EquipmentSize, EquipmentSize * 0.6);
            var geometry = mesh.ToMesh(true);
            var color = equipment.Category switch
            {
                EquipmentCategory.Conveyor => Colors.DimGray,
                EquipmentCategory.Electric => Colors.Gold,
                EquipmentCategory.Safety => Colors.OrangeRed,
                EquipmentCategory.Ventilation => Colors.SkyBlue,
                _ => Colors.DarkSlateGray
            };

            var model = CreateModel(geometry, color, 0.7);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Equipment, equipment.Id, equipment.Tooltip, color);
            labels.Add(new BillboardLabel3D(ToPoint3D(equipment.Position + new System.Numerics.Vector3(0, 0, 5)), equipment.Name, color));
        }

        private void AddSensor(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, SensorVisual sensor)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(ToPoint3D(sensor.Position), SensorSize, SensorSize, SensorSize);
            mesh.AddBox(ToPoint3D(sensor.Position + new System.Numerics.Vector3(0, 0, (float)(SensorSize * 0.7))), SensorSize * 0.6, SensorSize * 0.6, SensorSize * 0.4);
            var geometry = mesh.ToMesh(true);

            var color = sensor.Status switch
            {
                SensorVisualStatus.Alarm => Colors.Red,
                SensorVisualStatus.Warning => Colors.Gold,
                _ => Colors.Lime
            };

            var model = CreateModel(geometry, color, 0.6);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Sensor, sensor.Id, sensor.Tooltip, color);
            labels.Add(new BillboardLabel3D(ToPoint3D(sensor.Position + new System.Numerics.Vector3(0, 0, 4)), sensor.Tag, color));
        }

        private void AddDamper(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, DamperVisual damper)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(ToPoint3D(damper.Position), 10, 1.5, damper.Thickness <= 0 ? 2 : damper.Thickness * 10);
            var geometry = mesh.ToMesh(true);
            var color = damper.IsExplosionProof ? Color.FromRgb(255, 220, 0) : Color.FromRgb(230, 200, 20);

            var model = CreateModel(geometry, color, 0.4);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Damper, damper.Id, damper.Tooltip, color);
            labels.Add(new BillboardLabel3D(ToPoint3D(damper.Position + new System.Numerics.Vector3(0, 0, 3)), "Перемычка", color));
        }

        private void AddCrosscut(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, CrosscutVisual crosscut)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(ToPoint3D(crosscut.Position), 8, 2, crosscut.Thickness <= 0 ? 4 : crosscut.Thickness * 8);
            var geometry = mesh.ToMesh(true);
            var color = Color.FromArgb(180, 70, 120, 200);

            var model = CreateModel(geometry, color, 0.5);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Crosscut, crosscut.Id, crosscut.Tooltip, color);
            labels.Add(new BillboardLabel3D(ToPoint3D(crosscut.Position + new System.Numerics.Vector3(0, 0, 4)), "Перемычка", color));
        }

        private void AddPerson(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, List<BillboardLabel3D> labels, PersonVisual person)
        {
            var mesh = new MeshBuilder();
            var basePoint = ToPoint3D(person.Position);
            var headCenter = new Point3D(basePoint.X, basePoint.Y, basePoint.Z + PersonHeight * 0.8);
            mesh.AddCylinder(new Point3D(basePoint.X, basePoint.Y, basePoint.Z), new Point3D(basePoint.X, basePoint.Y, basePoint.Z + PersonHeight * 0.6), 1.2, 12);
            mesh.AddSphere(headCenter, 1.6, 16, 16);
            var geometry = mesh.ToMesh(true);

            var color = person.State switch
            {
                PersonState.Critical => Colors.Red,
                PersonState.Tired => Colors.DarkOrange,
                _ => Colors.LimeGreen
            };

            var model = CreateModel(geometry, color, 0.7);
            root.Children.Add(model);
            metadata[model] = new SceneElementInfo(SceneElementType.Person, person.Id, person.Tooltip, color);
            labels.Add(new BillboardLabel3D(headCenter, person.Name, color));
        }

        private void AddAtmosphere(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, AtmosphereSnapshot atmosphere)
        {
            foreach (var segment in atmosphere.Airflow)
            {
                var start = ToPoint3D(segment.Start);
                var end = ToPoint3D(segment.End);
                var directionVector = end - start;
                if (directionVector.LengthSquared < 1e-6)
                    continue;

                var mesh = new MeshBuilder();
                mesh.AddCylinder(start, end, 0.8, 8);
                directionVector.Normalize();
                mesh.AddCone(end, directionVector, 1.6, 0.0, 2.5, true, false, 12);
                var geometry = mesh.ToMesh(true);
                var color = Color.FromRgb(64, 156, 255);
                var model = CreateModel(geometry, color, 0.3);
                root.Children.Add(model);
                metadata[model] = new SceneElementInfo(SceneElementType.Atmosphere, 0, $"Поток {segment.Velocity:F2} м/с", color);
            }

            foreach (var gas in atmosphere.GasVolumes)
            {
                var mesh = new MeshBuilder();
                mesh.AddEllipsoid(ToPoint3D(gas.Center), 4, 4, 3, 16, 16);
                var geometry = mesh.ToMesh(true);
                var color = Color.FromArgb((byte)(100 + gas.NormalizedConcentration * 120), 200, 80, 40);
                var model = CreateModel(geometry, color, 0.1, true);
                root.Children.Add(model);
                metadata[model] = new SceneElementInfo(SceneElementType.Atmosphere, gas.BranchId, $"Газ {gas.Concentration:F2} %", color);
            }

            foreach (var fog in atmosphere.HumidityZones)
            {
                var mesh = new MeshBuilder();
                mesh.AddBox(Lerp(ToPoint3D(fog.Start), ToPoint3D(fog.End), 0.5), 6, 6, Math.Max(4, fog.NormalizedHumidity * 12));
                var geometry = mesh.ToMesh(true);
                var color = Color.FromArgb((byte)(60 + fog.NormalizedHumidity * 120), 160, 200, 220);
                var model = CreateModel(geometry, color, 0.05, true);
                root.Children.Add(model);
                metadata[model] = new SceneElementInfo(SceneElementType.Atmosphere, fog.BranchId, $"Влажность {fog.Humidity:F1} %", color);
            }
        }

        private static PerspectiveCamera CreateDefaultCamera(Rect3D bounds)
        {
            var size = Math.Max(Math.Max(bounds.SizeX, bounds.SizeY), bounds.SizeZ);
            var center = new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ / 2);
            return new PerspectiveCamera
            {
                Position = new Point3D(center.X - size * 0.8, center.Y - size * 0.8, center.Z + size * 1.2),
                LookDirection = new Vector3D(size * 0.8, size * 0.8, -size * 1.2),
                UpDirection = new Vector3D(0, 0, 1),
                FieldOfView = 55
            };
        }

        public PerspectiveCamera BuildDefaultCamera(Scene3DModel scene)
        {
            return CreateDefaultCamera(scene.Bounds);
        }

        private static GeometryModel3D CreateModel(MeshGeometry3D geometry, Color color, double specularFactor, bool transparent = false)
        {
            var materialColor = transparent ? Color.FromArgb((byte)(color.A * 0.6), color.R, color.G, color.B) : color;
            var brush = new SolidColorBrush(materialColor);
            if (!brush.IsFrozen) brush.Freeze();
            var diffuse = new DiffuseMaterial(brush);
            var specular = new SpecularMaterial(new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)), specularFactor);
            var group = new MaterialGroup();
            group.Children.Add(diffuse);
            group.Children.Add(specular);
            var model = new GeometryModel3D(geometry, group)
            {
                BackMaterial = group
            };
            return model;
        }

        private static Rect3D ToRect3D(SceneBounds bounds)
        {
            var size = bounds.Max - bounds.Min;
            return new Rect3D(bounds.Min.X, bounds.Min.Y, bounds.Min.Z, Math.Max(size.X, 10), Math.Max(size.Y, 10), Math.Max(size.Z, 10));
        }

        private static Point3D ToPoint3D(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

        private static Color EvaluateBranchColor(BranchVisual branch, VisualizationColorMode mode)
        {
            if (branch.IsReverseFlow)
                return Colors.Crimson;

            double value = mode switch
            {
                VisualizationColorMode.Pressure => branch.PressureNormalized,
                VisualizationColorMode.Velocity => branch.VelocityNormalized,
                VisualizationColorMode.Temperature => branch.TemperatureNormalized,
                VisualizationColorMode.Gas => branch.GasNormalized,
                VisualizationColorMode.Methane => branch.MethaneNormalized,
                VisualizationColorMode.Critical => branch.IsCritical ? 1.0 : 0.0,
                _ => branch.VelocityNormalized
            };

            return mode == VisualizationColorMode.Critical
                ? (branch.IsCritical ? Colors.Red : Colors.SteelBlue)
                : EvaluateGradient(value);
        }

        private static Color EvaluateNodeColor(NodeVisual node, VisualizationColorMode mode)
        {
            double value = mode switch
            {
                VisualizationColorMode.Pressure => node.PressureNormalized,
                VisualizationColorMode.Temperature => node.TemperatureNormalized,
                VisualizationColorMode.Gas or VisualizationColorMode.Methane => node.GasNormalized,
                _ => node.PressureNormalized
            };
            return EvaluateGradient(value);
        }

        private static Color EvaluateGradient(double value)
        {
            value = Math.Clamp(value, 0, 1);
            var stops = new[]
            {
                (0.0, Colors.DarkBlue),
                (0.25, Colors.CornflowerBlue),
                (0.5, Colors.LawnGreen),
                (0.75, Colors.Orange),
                (1.0, Colors.Red)
            };

            for (int i = 1; i < stops.Length; i++)
            {
                if (value <= stops[i].Item1)
                {
                    var (p0, c0) = stops[i - 1];
                    var (p1, c1) = stops[i];
                    var t = (value - p0) / Math.Max(p1 - p0, 1e-6);
                    return Lerp(c0, c1, t);
                }
            }

            return stops[^1].Item2;
        }

        private static Color Lerp(Color a, Color b, double t)
        {
            byte LerpByte(byte x, byte y) => (byte)(x + (y - x) * t);
            return Color.FromArgb(LerpByte(a.A, b.A), LerpByte(a.R, b.R), LerpByte(a.G, b.G), LerpByte(a.B, b.B));
        }

        private static Point3D Lerp(Point3D a, Point3D b, double t)
        {
            return new Point3D(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }
    }
}
