using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace AeroMod.UI.Services
{
    public enum SceneElementType
    {
        Node,
        Branch,
        Fan,
        Equipment,
        Sensor,
        Damper,
        Crosscut,
        Person,
        Atmosphere
    }

    public sealed class SceneElementInfo
    {
        public SceneElementInfo(SceneElementType type, int id, string tooltip, Color baseColor)
        {
            Type = type;
            Id = id;
            Tooltip = tooltip;
            BaseColor = baseColor;
        }

        public SceneElementType Type { get; }
        public int Id { get; }
        public string Tooltip { get; }
        public Color BaseColor { get; }
    }

    public sealed class BillboardLabel3D
    {
        public BillboardLabel3D(Point3D position, string text, Color color)
        {
            Position = position;
            Text = text;
            Color = color;
        }

        public Point3D Position { get; }
        public string Text { get; }
        public Color Color { get; }
    }

    public sealed class Scene3DModel
    {
        public Scene3DModel(Model3DGroup root, Dictionary<Model3D, SceneElementInfo> metadata, Rect3D bounds, IReadOnlyList<BillboardLabel3D> labels)
        {
            Root = root;
            Metadata = metadata;
            Bounds = bounds;
            Labels = labels;
        }

        public Model3DGroup Root { get; }
        public Dictionary<Model3D, SceneElementInfo> Metadata { get; }
        public Rect3D Bounds { get; }
        public IReadOnlyList<BillboardLabel3D> Labels { get; }
    }
}
