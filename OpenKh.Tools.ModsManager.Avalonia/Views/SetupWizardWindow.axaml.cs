using OpenKh.Tools.ModsManager.Avalonia.ViewModels;

namespace OpenKh.Tools.ModsManager.Avalonia.Views
{
    public partial class SetupWizardWindow : DialogWindow
    {
        public SetupWizardWindow()
        {
            InitializeComponent();
            // Closing the wizard stops a running extraction, as in the Windows app.
            Closed += (_, _) => (DataContext as SetupWizardViewModel)?.Cancel();
        }
    }
}
