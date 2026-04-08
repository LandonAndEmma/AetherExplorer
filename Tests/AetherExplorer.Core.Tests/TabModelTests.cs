using AetherExplorer.Core.Models;
using Xunit;

namespace AetherExplorer.Core.Tests;

public class TabModelTests
{
    [Fact]
    public void NavigateBackForward_Works()
    {
        var tab = new TabModel();
        tab.Navigate("/tmp");
        tab.Navigate("/var");

        var back = tab.GoBack();
        Assert.Equal("/tmp", back);

        var forward = tab.GoForward();
        Assert.Equal("/var", forward);
    }
}
