using System.Collections.ObjectModel;

namespace Bloxstrap.Models.Persistable
{
    public class Settings
    {
        // bloxstrap configuration
        public BootstrapperStyle BootstrapperStyle { get; set; } = BootstrapperStyle.FluentDialog;
        public BootstrapperIcon BootstrapperIcon { get; set; } = BootstrapperIcon.IconDogeStrap;
        public string BootstrapperTitle { get; set; } = App.ProjectName;
        public string BootstrapperIconCustomLocation { get; set; } = "";
        public GameCollection? QuickGames { get; set; }
        public bool SeasonalThemes { get; set; }
        public bool SeasonalEffects { get; set; } = true;
        public string EffectStyle { get; set; } = "Auto";
        public int EffectDensity { get; set; } = 100;
        public bool UseCustomAppBackground { get; set; }
        public string Landscape { get; set; } = "Sunset";

        public Theme Theme { get; set; } = Theme.Default;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DeveloperMode { get; set; } = false;
        public bool CheckForUpdates { get; set; } = true;
        public bool ConfirmLaunches { get; set; } = false;
        public string Locale { get; set; } = "nil";
        public bool UseFastFlagManager { get; set; } = true;
        public bool WPFSoftwareRender { get; set; } = false;
        public bool EnableAnalytics { get; set; } = false;
        public string DogeAccent { get; set; } = DogeAccents.Landscape;
        public bool BackgroundUpdatesEnabled { get; set; } = false;
        public bool EnableFullbright { get; set; }
        public string PlayerLoadingIcon { get; set; } = "";
        public string PlayerMenuIcon { get; set; } = "";
        public bool PlayerUpdatesEnabled { get; set; } = true;

        public string PlayerChannel { get; set; } = "";

        public string PlayerVersionOverride { get; set; } = "";

        public static bool IsPlayerVersionId(string value) =>
            Regex.IsMatch(value, @"\Aversion-[0-9a-fA-F]{16}\z");
        public bool DebugDisableVersionPackageCleanup { get; set; } = false;
        public string? SelectedCustomTheme { get; set; } = null;
        public WebEnvironment WebEnvironment { get; set; } = WebEnvironment.Production;

        // integration configuration
        public bool ShowSessionOverlay { get; set; }
        public OverlayLayout? Overlay { get; set; }
        public int SessionOverlayCorner { get; set; } = 1;
        public bool EnableActivityTracking { get; set; } = true;
        public bool UseDiscordRichPresence { get; set; } = true;
        public bool HideRPCButtons { get; set; } = true;
        public bool ShowAccountOnRichPresence { get; set; } = false;
        public bool ShowServerDetails { get; set; } = false;
        public ObservableCollection<CustomIntegration> CustomIntegrations { get; set; } = new();

        // mod preset configuration
        public bool UseDisableAppPatch { get; set; } = false;

        // DogeStrap features - every one of them is off by default

        /// <summary>Global Settings editor (GlobalBasicSettings_13.xml) + auto-creation of that file</summary>
        public bool EnableGlobalSettingsEditor { get; set; } = false;

        /// <summary>Relaunch Roblox in the same server a few seconds after it crashed</summary>
        public bool EnableAutoRejoin { get; set; } = false;
    }
}
