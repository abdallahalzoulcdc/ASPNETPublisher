namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Windows Forms implementation of system dialogs.
/// </summary>
public class SystemDialogs : ISystemDialogs
{
    public string? ShowOpenFileDialog(string filter, string title)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = filter,
            Title = title,
            CheckFileExists = true,
            CheckPathExists = true
        };

        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
    }

    public string? ShowSaveFileDialog(string filter, string title, string defaultFileName)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = filter,
            Title = title,
            FileName = defaultFileName,
            OverwritePrompt = true,
            CheckPathExists = true
        };

        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
    }
}
