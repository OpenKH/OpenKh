using Avalonia.Controls;
using OpenKh.Tools.ModsManager.Avalonia.ViewModels;
using System;

namespace OpenKh.Tools.ModsManager.Avalonia.Views
{
    /// <summary>A window that closes when its <see cref="DialogViewModel"/> asks, with the dialog result.</summary>
    public class DialogWindow : Window
    {
        protected override Type StyleKeyOverride => typeof(Window);

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (DataContext is DialogViewModel dialog)
            {
                if (dialog.IsClosed)
                    Close(false);
                else
                    dialog.CloseRequested += accepted => Close(accepted);
            }
        }
    }
}
