using System;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class NodeEditorViewModel : BaseViewModel
    {
        private readonly Node _original;

        public NodeEditorViewModel(Node node)
        {
            _original = node ?? throw new ArgumentNullException(nameof(node));
            EditableNode = Clone(node);
            NodeTypes = Enum.GetValues(typeof(Node.NodeType));

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Node EditableNode { get; }

        public Array NodeTypes { get; }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            Copy(EditableNode, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Node Clone(Node source)
        {
            return new Node
            {
                Id = source.Id,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Type = source.Type,
                Pressure = source.Pressure
            };
        }

        private static void Copy(Node source, Node target)
        {
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
            target.Type = source.Type;
            target.Pressure = source.Pressure;
        }
    }
}
