using OS.Infrastructure.Security;
using OS.Presentation.UI.Navigation;
using Xunit;

namespace OS.Tests;

public class NavigationTargetAccessTests
{
    [Fact]
    public void Products_MenuTarget_IsMappedToWarehouseModule()
    {
        var result = NavigationTargetAccess.TryGetRequiredAccess("Products", out var module, out var level);

        Assert.True(result);
        Assert.Equal(ModuleCode.Warehouse, module);
        Assert.Equal(PermissionLevel.Read, level);
    }
}
