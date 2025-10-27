namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service for showing system dialogs.
/// </summary>
public interface ISystemDialogs
{
    /// <summary>
    /// Shows an open file dialog and returns the selected file path.
    /// </summary>
    string? ShowOpenFileDialog(string filter, string title);

    /// <summary>
    /// Shows a save file dialog and returns the selected file path.
    /// </summary>
    string? ShowSaveFileDialog(string filter, string title, string defaultFileName);
}
