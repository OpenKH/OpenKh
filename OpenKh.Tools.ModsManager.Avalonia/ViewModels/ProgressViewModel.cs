namespace OpenKh.Tools.ModsManager.Avalonia.ViewModels
{
    /// <summary>"Installing mod..." / "Updating mod...": the mod, a progress bar and the current step.</summary>
    public class ProgressViewModel : DialogViewModel
    {
        private string _progressText = "Initializing";
        private double _progressValue;

        public ProgressViewModel(string operationName, string modName)
        {
            OperationName = operationName;
            ModName = modName;
        }

        public string OperationName { get; }
        public string ModName { get; }
        public string Title => $"{OperationName} mod...";
        public string Heading => $"{OperationName} the mod {ModName}...";

        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        public double ProgressValue
        {
            get => _progressValue;
            set => SetProperty(ref _progressValue, value);
        }
    }
}
