using System.Windows.Controls;

namespace OS.Presentation.UI.Views
{
    public partial class PrivacyShieldView : UserControl
    {
        public PrivacyShieldView()
        {
            InitializeComponent();
            OS.Presentation.Localization.LocalizedText.ApplyTree(this);
        }
    }
}
