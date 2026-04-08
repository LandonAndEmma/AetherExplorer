using AetherExplorer.Core.Models;
using Xunit;

namespace AetherExplorer.Core.Tests;

public class FileItemTests
{
    [Theory]
    [InlineData(50, "50 B")]
    [InlineData(2048, "2.0 KB")]
    public void FormatSize_ReturnsExpected(long input, string expected)
    {
        Assert.Equal(expected, FileItem.FormatSize(input));
    }
}
