using System.ComponentModel;
using System.Windows.Media;

namespace Bloxstrap.Models
{
    public class BootstrapperIconEntry : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        internal void RefreshImage() => PropertyChanged?.Invoke(this, new(nameof(ImageSource)));

        public BootstrapperIcon IconType { get; set; }
        public ImageSource ImageSource => IconType.GetIcon().GetImageSource();
    }
}
