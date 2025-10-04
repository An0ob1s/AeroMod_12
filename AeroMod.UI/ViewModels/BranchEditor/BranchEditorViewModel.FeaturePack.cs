
using System.Collections.ObjectModel;
using System.Linq;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.BranchEditor
{
    public partial class BranchEditorViewModel
    {
        public ObservableCollection<Branch> AdjacentAtStart { get; } = new();
        public ObservableCollection<Branch> AdjacentAtEnd { get; } = new();
        public ObservableCollection<Node> AvailableNodes { get; } = new();

        private Branch? _startAdjacentBranch;
        public Branch? StartAdjacentBranch { get => _startAdjacentBranch; set => Set(ref _startAdjacentBranch, value); }

        private Branch? _endAdjacentBranch;
        public Branch? EndAdjacentBranch { get => _endAdjacentBranch; set => Set(ref _endAdjacentBranch, value); }

        private Node? _selectedStartNode;
        public Node? SelectedStartNode
        {
            get => _selectedStartNode;
            set
            {
                if (Set(ref _selectedStartNode, value))
                    EditableBranch.StartNodeId = value?.Id ?? 0;
            }
        }

        private Node? _selectedEndNode;
        public Node? SelectedEndNode
        {
            get => _selectedEndNode;
            set
            {
                if (Set(ref _selectedEndNode, value))
                    EditableBranch.EndNodeId = value?.Id ?? 0;
            }
        }

        public void RefreshAdjacency()
        {
            AdjacentAtStart.Clear();
            AdjacentAtEnd.Clear();
            if (EditableBranch == null) return;

            var branches = _mainVm?.Branches ?? new ObservableCollection<Branch>();
            foreach (var b in branches)
            {
                if (b.Id == EditableBranch.Id) continue;
                if (b.StartNodeId == EditableBranch.StartNodeId || b.EndNodeId == EditableBranch.StartNodeId)
                    AdjacentAtStart.Add(b);
                if (b.StartNodeId == EditableBranch.EndNodeId || b.EndNodeId == EditableBranch.EndNodeId)
                    AdjacentAtEnd.Add(b);
            }
        }

        public void RefreshNodes()
        {
            AvailableNodes.Clear();
            var nodes = _mainVm?.Nodes ?? new ObservableCollection<Node>();
            foreach (var node in nodes)
                AvailableNodes.Add(node);

            SelectedStartNode = AvailableNodes.FirstOrDefault(n => n.Id == EditableBranch.StartNodeId);
            SelectedEndNode = AvailableNodes.FirstOrDefault(n => n.Id == EditableBranch.EndNodeId);
        }
    }
}

