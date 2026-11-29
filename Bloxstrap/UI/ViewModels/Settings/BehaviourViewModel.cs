namespace Bloxstrap.UI.ViewModels.Settings
{
    public class BehaviourViewModel : NotifyPropertyChangedViewModel
    {
        public bool ConfirmLaunches
        {
            get => App.Settings.Prop.ConfirmLaunches;
            set => App.Settings.Prop.ConfirmLaunches = value;
        }

        public bool BackgroundUpdates
        {
            get => App.Settings.Prop.BackgroundUpdatesEnabled;
            set => App.Settings.Prop.BackgroundUpdatesEnabled = value;
        }

        public string PlayerVersionOverride
        {
            get => App.Settings.Prop.PlayerVersionOverride;
            set
            {
                string id = value.Trim().ToLowerInvariant();
                if (id.Length > 0 && !Models.Persistable.Settings.IsPlayerVersionId(id))
                    throw new ArgumentException(Strings.Menu_Behaviour_PlayerVersion_Invalid);

                App.Settings.Prop.PlayerVersionOverride = id;
            }
        }

        public bool AutoRejoinEnabled
        {
            get => App.Settings.Prop.EnableAutoRejoin;
            set => App.Settings.Prop.EnableAutoRejoin = value;
        }

        public bool EnableFullbright
        {
            get => App.Settings.Prop.EnableFullbright;
            set
            {
                if (value && !EnableFullbright && Frontend.ShowMessageBox(Strings.Menu_Fullbright_Warning,
                    System.Windows.MessageBoxImage.Warning, System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes)
                {
                    System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() => OnPropertyChanged(nameof(EnableFullbright))));
                    return;
                }
                App.Settings.Prop.EnableFullbright = value;
            }
        }

        public bool IsRobloxInstallationMissing => !App.IsPlayerInstalled && !App.IsStudioInstalled;

        public bool ForceRobloxReinstallation
        {
            get => App.State.Prop.ForceReinstall || IsRobloxInstallationMissing;
            set => App.State.Prop.ForceReinstall = value;
        }
    }
}
