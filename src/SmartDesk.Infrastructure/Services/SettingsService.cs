using SmartDesk.Application.Interfaces;

namespace SmartDesk.Infrastructure.Services;

public class SettingsService : ISettingsService
{
    private bool _autoAssignEnabled = false;

    public bool AutoAssignEnabled => _autoAssignEnabled;

    public void SetAutoAssign(bool enabled) => _autoAssignEnabled = enabled;
}
