using AspNetPublisher.WinForms.Services;

namespace AspNetPublisher.WinForms;

static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Create service instances
        var projectInspector = new ProjectInspector();
        var publishService = new PublishService();
        var zipService = new ZipService();
        var systemDialogs = new SystemDialogs();

        // Create and run the main form
        var mainForm = new MainForm(
            projectInspector,
            publishService,
            zipService,
            systemDialogs);

        Application.Run(mainForm);
    }
}
