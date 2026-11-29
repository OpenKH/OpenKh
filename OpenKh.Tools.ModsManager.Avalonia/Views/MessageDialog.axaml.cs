using Avalonia.Controls;

namespace OpenKh.Tools.ModsManager.Avalonia.Views
{
    /// <summary>A message with OK, or a question with Yes / No (No is the default when closed).</summary>
    public partial class MessageDialog : Window
    {
        public MessageDialog() => InitializeComponent();

        public MessageDialog(string text, string title, bool yesNo) : this()
        {
            Title = title;
            Message.Text = text;
            YesButton.IsVisible = yesNo;
            NoButton.IsVisible = yesNo;
            OkButton.IsVisible = !yesNo;
            YesButton.Click += (_, _) => Close(true);
            NoButton.Click += (_, _) => Close(false);
            OkButton.Click += (_, _) => Close(true);
        }
    }
}
