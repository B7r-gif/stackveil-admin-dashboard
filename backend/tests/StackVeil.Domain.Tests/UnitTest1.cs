using StackVeil.Domain.Common;

namespace StackVeil.Domain.Tests;

public sealed class RoleKeysTests
{
    [Fact]
    public void RoleKeys_ContainExpectedRolesOnce()
    {
        Assert.Equal(
            new[] { RoleKeys.Admin, RoleKeys.Manager, RoleKeys.Developer, RoleKeys.Viewer },
            RoleKeys.All);
        Assert.Equal(RoleKeys.All.Length, RoleKeys.All.Distinct(StringComparer.Ordinal).Count());
    }
}