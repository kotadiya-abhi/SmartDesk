using FluentAssertions;
using SmartDesk.Infrastructure.Services;

namespace SmartDesk.Tests.Services;

public class SettingsServiceTests
{
    [Fact]
    public void AutoAssignEnabled_DefaultsToFalse()
    {
        var svc = new SettingsService();
        svc.AutoAssignEnabled.Should().BeFalse();
    }

    [Fact]
    public void SetAutoAssign_True_EnablesAutoAssign()
    {
        var svc = new SettingsService();
        svc.SetAutoAssign(true);
        svc.AutoAssignEnabled.Should().BeTrue();
    }

    [Fact]
    public void SetAutoAssign_False_DisablesAutoAssign()
    {
        var svc = new SettingsService();
        svc.SetAutoAssign(true);
        svc.SetAutoAssign(false);
        svc.AutoAssignEnabled.Should().BeFalse();
    }
}
