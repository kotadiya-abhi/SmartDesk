namespace SmartDesk.Application.Interfaces;

public interface ISettingsService
{
    bool AutoAssignEnabled { get; }
    void SetAutoAssign(bool enabled);
}
