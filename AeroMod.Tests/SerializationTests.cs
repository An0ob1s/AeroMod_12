
using Xunit;
using AeroMod.UI.Services;
using AeroMod.UI.DTO;
using System.IO;
using System.Threading.Tasks;

namespace AeroMod.Tests
{
    public class SerializationTests
    {
        [Fact]
        public async Task SaveAndLoadProjectDto_ShouldWork()
        {
            var service = new SerializationService();
            var dto = new ProjectDto { Mines = { new AeroMod.Domain.Entities.Mine { Id = 1, Name = "TestMine" } } };

            var file = Path.GetTempFileName();
            await service.SaveAsync(file, dto);

            var loaded = await service.LoadAsync(file);

            Assert.NotNull(loaded);
            Assert.Single(loaded!.Mines);
            Assert.Equal("TestMine", loaded.Mines[0].Name);
        }
    }
}
