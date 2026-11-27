using PostalTracking.Core.Services;
using Xunit;

namespace PostalTracking.Tests;

public class TrackingCodeGeneratorTests
{
    [Fact]
    public void GenerateCode_ShouldStartWithVNAndBeValidFormat()
    {
        // Arrange
        var generator = new TrackingCodeGenerator();

        // Act
        var code = generator.GenerateCode();

        // Assert
        Assert.NotNull(code);
        Assert.StartsWith("VN", code);
        Assert.True(code.Length >= 10, "Tracking code should have adequate length");
    }

    [Fact]
    public void GenerateCode_ShouldGenerateUniqueCodes()
    {
        // Arrange
        var generator = new TrackingCodeGenerator();
        var set = new HashSet<string>();

        // Act & Assert
        for (int i = 0; i < 500; i++)
        {
            var code = generator.GenerateCode();
            Assert.DoesNotContain(code, set);
            set.Add(code);
        }
    }
}
