using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>A view-model shown in its own window, which closes when the view-model asks.</summary>
    public abstract class DialogViewModel : ObservableObject
    {
        public event Action<bool> CloseRequested;

        public bool IsClosed { get; private set; }

        public void Close(bool accepted = false)
        {
            IsClosed = true;
            CloseRequested?.Invoke(accepted);
        }
    }
}
