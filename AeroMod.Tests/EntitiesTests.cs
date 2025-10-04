
using Xunit;
using AeroMod.Domain.Entities;

namespace AeroMod.Tests
{
    public class EntitiesTests
    {
        [Fact]
        public void Mine_ShouldInitialize()
        {
            var mine = new Mine { Id = 1, Name = "Шахта №1" };
            Assert.Equal(1, mine.Id);
            Assert.Equal("Шахта №1", mine.Name);
        }

        [Fact]
        public void Branch_ShouldLinkNodes()
        {
            var branch = new Branch { Id = 10, StartNodeId = 1, EndNodeId = 2 };
            Assert.Equal(1, branch.StartNodeId);
            Assert.Equal(2, branch.EndNodeId);
        }
    }
}
