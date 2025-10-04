
using Xunit;
using System.Windows;
using AeroMod.UI.Converters;

namespace AeroMod.Tests
{
    public class ConvertersTests
    {
        [Fact]
        public void BoolToVisibilityConverter_ShouldWork()
        {
            var conv = new BoolToVisibilityConverter();
            Assert.Equal(Visibility.Visible, conv.Convert(true, null, null, null));
            Assert.Equal(Visibility.Collapsed, conv.Convert(false, null, null, null));
        }

        [Fact]
        public void PercentFlexibleConverter_ShouldConvert()
        {
            var conv = new PercentFlexibleConverter();
            var val = conv.Convert(0.5, typeof(double), null, null);
            Assert.StartsWith("50", val?.ToString());
        }
    }
}
