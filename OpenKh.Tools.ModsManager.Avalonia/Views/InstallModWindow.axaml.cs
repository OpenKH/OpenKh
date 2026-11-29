namespace OpenKh.Tools.ModsManager.Avalonia.Views
{
    public partial class InstallModWindow : DialogWindow
    {
        public InstallModWindow()
        {
            InitializeComponent();
            Opened += (_, _) => RepositoryBox.Focus();
        }
    }
}
