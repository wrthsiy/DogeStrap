namespace Bloxstrap.UI.ViewModels.Settings;

public class DeploymentViewModel
{
    public bool UpdateCheckingEnabled
    {
        get => App.Settings.Prop.CheckForUpdates;
        set => App.Settings.Prop.CheckForUpdates = value;
    }

    public bool IsRobloxInstallationMissing => !App.IsPlayerInstalled && !App.IsStudioInstalled;

    public bool ForceRobloxReinstallation
    {
        get => App.State.Prop.ForceReinstall || IsRobloxInstallationMissing;
        set => App.State.Prop.ForceReinstall = value;
    }

    public bool PlayerUpdatesEnabled
    {
        get => App.Settings.Prop.PlayerUpdatesEnabled;
        set => App.Settings.Prop.PlayerUpdatesEnabled = value;
    }
}
