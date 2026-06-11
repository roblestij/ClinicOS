using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OS.Presentation.UI.ViewModels
{
    /// <summary>
    /// ViewModel for the PrivacyShield overlay. Exposes a bindable IsVisible property.
    /// </summary>
    public class PrivacyShieldViewModel : INotifyPropertyChanged
    {
        private bool _isVisible;
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible != value)
                {
                    _isVisible = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
