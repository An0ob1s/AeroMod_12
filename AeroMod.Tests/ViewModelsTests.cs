
using Xunit;
using AeroMod.UI.ViewModels;

namespace AeroMod.Tests
{
    public class ViewModelsTests
    {
        [Fact]
        public void NewModel_ShouldLoadDemoData()
        {
            var vm = new MainWindowViewModel();
            vm.NewModel();
            Assert.NotEmpty(vm.Mines);
            Assert.NotEmpty(vm.Branches);
        }

        [Fact]
        public void AddNode_ShouldAddNode()
        {
            var vm = new MainWindowViewModel();
            vm.AddNode();
            Assert.Single(vm.Nodes);
        }
    }
}
