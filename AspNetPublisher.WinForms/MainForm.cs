using AspNetPublisher.WinForms.Services;

namespace AspNetPublisher.WinForms;

/// <summary>
/// Main form for ASP.NET Core project publisher.
/// </summary>
public partial class MainForm : Form
{
    private readonly IProjectInspector _projectInspector;
    private readonly IPublishService _publishService;
    private readonly IZipService _zipService;
    private readonly ISystemDialogs _systemDialogs;

    private CancellationTokenSource? _cancellationTokenSource;
    private string? _selectedProjectPath;
    private string? _selectedZipPath;
    private bool _isOperationInProgress;

    // UI Controls
    private TextBox _projectPathTextBox = null!;
    private Button _browseProjectButton = null!;
    private TextBox _zipPathTextBox = null!;
    private Button _browseZipButton = null!;
    private Label _projectInfoLabel = null!;
    private Button _publishButton = null!;
    private ProgressBar _progressBar = null!;
    private TextBox _logTextBox = null!;
    private Button _cancelButton = null!;

    public MainForm(
        IProjectInspector projectInspector,
        IPublishService publishService,
        IZipService zipService,
        ISystemDialogs systemDialogs)
    {
        _projectInspector = projectInspector ?? throw new ArgumentNullException(nameof(projectInspector));
        _publishService = publishService ?? throw new ArgumentNullException(nameof(publishService));
        _zipService = zipService ?? throw new ArgumentNullException(nameof(zipService));
        _systemDialogs = systemDialogs ?? throw new ArgumentNullException(nameof(systemDialogs));

        InitializeComponent();
    }

    private void InitializeComponent()
    {
        // Form setup
        Text = "ASP.NET Core Publisher";
        Size = new Size(900, 700);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 600);

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(10),
            AutoSize = true
        };

        // Configure row styles
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Project selection
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Zip selection
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Project info
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F)); // Publish button
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F)); // Progress bar
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Log area
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F)); // Cancel button

        // Row 0: Project Selection
        var projectPanel = CreateProjectSelectionPanel();
        mainPanel.Controls.Add(projectPanel, 0, 0);

        // Row 1: ZIP Output Selection
        var zipPanel = CreateZipSelectionPanel();
        mainPanel.Controls.Add(zipPanel, 0, 1);

        // Row 2: Project Info Label
        _projectInfoLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font.FontFamily, 9F, FontStyle.Regular),
            ForeColor = Color.Gray,
            Text = "Select an ASP.NET Core project to begin..."
        };
        mainPanel.Controls.Add(_projectInfoLabel, 0, 2);

        // Row 3: Publish Button
        _publishButton = new Button
        {
            Text = "Publish && Zip",
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, 12F, FontStyle.Bold),
            Enabled = false,
            Height = 45
        };
        _publishButton.Click += PublishButton_Click;
        mainPanel.Controls.Add(_publishButton, 0, 3);

        // Row 4: Progress Bar
        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Style = ProgressBarStyle.Continuous,
            Minimum = 0,
            Maximum = 100
        };
        mainPanel.Controls.Add(_progressBar, 0, 4);

        // Row 5: Log TextBox
        var logPanel = new Panel { Dock = DockStyle.Fill };
        _logTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9F),
            BackColor = Color.White
        };
        logPanel.Controls.Add(_logTextBox);
        mainPanel.Controls.Add(logPanel, 0, 5);

        // Row 6: Cancel Button
        _cancelButton = new Button
        {
            Text = "Cancel",
            Dock = DockStyle.Fill,
            Enabled = false,
            Height = 40
        };
        _cancelButton.Click += CancelButton_Click;
        mainPanel.Controls.Add(_cancelButton, 0, 6);

        Controls.Add(mainPanel);
    }

    private Panel CreateProjectSelectionPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));

        _projectPathTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            PlaceholderText = "Select a .csproj file..."
        };
        panel.Controls.Add(_projectPathTextBox, 0, 0);

        _browseProjectButton = new Button
        {
            Text = "Browse Project",
            Dock = DockStyle.Fill
        };
        _browseProjectButton.Click += BrowseProjectButton_Click;
        panel.Controls.Add(_browseProjectButton, 1, 0);

        return panel;
    }

    private Panel CreateZipSelectionPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));

        _zipPathTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            PlaceholderText = "Select output ZIP location..."
        };
        panel.Controls.Add(_zipPathTextBox, 0, 0);

        _browseZipButton = new Button
        {
            Text = "Choose Output Zip",
            Dock = DockStyle.Fill
        };
        _browseZipButton.Click += BrowseZipButton_Click;
        panel.Controls.Add(_browseZipButton, 1, 0);

        return panel;
    }

    private async void BrowseProjectButton_Click(object? sender, EventArgs e)
    {
        if (_isOperationInProgress) return;

        var projectPath = _systemDialogs.ShowOpenFileDialog(
            "C# Project Files (*.csproj)|*.csproj",
            "Select ASP.NET Core Project");

        if (string.IsNullOrEmpty(projectPath))
            return;

        _selectedProjectPath = projectPath;
        _projectPathTextBox.Text = projectPath;

        // Inspect the project
        AppendLog($"Inspecting project: {Path.GetFileName(projectPath)}");
        var result = await _projectInspector.InspectProjectAsync(projectPath);

        if (result.IsValid && result.IsWebSdk)
        {
            var framework = result.TargetFramework ?? "unknown";
            _projectInfoLabel.Text = $"✓ ASP.NET Core Web SDK | Target Framework: {framework}";
            _projectInfoLabel.ForeColor = Color.Green;
            AppendLog($"Valid ASP.NET Core project detected. Target Framework: {framework}");
        }
        else
        {
            _projectInfoLabel.Text = $"✗ {result.ErrorMessage}";
            _projectInfoLabel.ForeColor = Color.Red;
            AppendLog($"ERROR: {result.ErrorMessage}");
            _selectedProjectPath = null;
        }

        UpdatePublishButtonState();
    }

    private void BrowseZipButton_Click(object? sender, EventArgs e)
    {
        if (_isOperationInProgress) return;

        var projectName = !string.IsNullOrEmpty(_selectedProjectPath)
            ? Path.GetFileNameWithoutExtension(_selectedProjectPath)
            : "publish";

        var zipPath = _systemDialogs.ShowSaveFileDialog(
            "ZIP Files (*.zip)|*.zip",
            "Choose Output ZIP Location",
            $"{projectName}-publish.zip");

        if (string.IsNullOrEmpty(zipPath))
            return;

        _selectedZipPath = zipPath;
        _zipPathTextBox.Text = zipPath;

        UpdatePublishButtonState();
    }

    private async void PublishButton_Click(object? sender, EventArgs e)
    {
        if (_isOperationInProgress || string.IsNullOrEmpty(_selectedProjectPath) || string.IsNullOrEmpty(_selectedZipPath))
            return;

        _isOperationInProgress = true;
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            // Update UI
            _publishButton.Enabled = false;
            _cancelButton.Enabled = true;
            _browseProjectButton.Enabled = false;
            _browseZipButton.Enabled = false;
            _logTextBox.Clear();
            _progressBar.Style = ProgressBarStyle.Marquee;

            AppendLog("═══════════════════════════════════════════════════════════");
            AppendLog("STARTING PUBLISH & ZIP OPERATION");
            AppendLog("═══════════════════════════════════════════════════════════");
            AppendLog("");

            // Create temp publish directory
            var tempPublishDir = Path.Combine(Path.GetTempPath(), $"AspNetPublish_{Guid.NewGuid():N}");
            AppendLog($"Temporary publish directory: {tempPublishDir}");
            AppendLog("");

            try
            {
                // Step 1: Publish
                AppendLog("STEP 1: Publishing project...");
                AppendLog("───────────────────────────────────────────────────────────");

                var progress = new Progress<string>(message =>
                {
                    if (InvokeRequired)
                        Invoke(() => AppendLog(message));
                    else
                        AppendLog(message);
                });

                var publishResult = await _publishService.PublishAsync(
                    _selectedProjectPath,
                    tempPublishDir,
                    progress,
                    _cancellationTokenSource.Token);

                if (!publishResult.Success)
                {
                    AppendLog("");
                    AppendLog("═══════════════════════════════════════════════════════════");
                    AppendLog("PUBLISH FAILED");
                    AppendLog("═══════════════════════════════════════════════════════════");
                    AppendLog(publishResult.ErrorMessage ?? "Unknown error");
                    MessageBox.Show(
                        $"Publish failed: {publishResult.ErrorMessage}",
                        "Publish Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                AppendLog("");
                AppendLog("STEP 2: Creating ZIP archive...");
                AppendLog("───────────────────────────────────────────────────────────");

                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 0;

                var zipProgress = new Progress<int>(percent =>
                {
                    if (InvokeRequired)
                        Invoke(() => _progressBar.Value = percent);
                    else
                        _progressBar.Value = percent;
                });

                var zipResult = await _zipService.CreateZipAsync(
                    tempPublishDir,
                    _selectedZipPath,
                    zipProgress,
                    _cancellationTokenSource.Token);

                if (!zipResult.Success)
                {
                    AppendLog("");
                    AppendLog("═══════════════════════════════════════════════════════════");
                    AppendLog("ZIP CREATION FAILED");
                    AppendLog("═══════════════════════════════════════════════════════════");
                    AppendLog(zipResult.ErrorMessage ?? "Unknown error");
                    MessageBox.Show(
                        $"ZIP creation failed: {zipResult.ErrorMessage}",
                        "ZIP Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                AppendLog($"ZIP created successfully: {_selectedZipPath}");
                AppendLog("");
                AppendLog("═══════════════════════════════════════════════════════════");
                AppendLog("OPERATION COMPLETED SUCCESSFULLY");
                AppendLog("═══════════════════════════════════════════════════════════");

                MessageBox.Show(
                    $"Publish and ZIP completed successfully!\n\nOutput: {_selectedZipPath}",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            finally
            {
                // Clean up temp directory
                if (Directory.Exists(tempPublishDir))
                {
                    try
                    {
                        AppendLog($"Cleaning up temporary directory: {tempPublishDir}");
                        Directory.Delete(tempPublishDir, recursive: true);
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"Warning: Failed to clean up temp directory: {ex.Message}");
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            AppendLog("");
            AppendLog("═══════════════════════════════════════════════════════════");
            AppendLog("OPERATION CANCELLED BY USER");
            AppendLog("═══════════════════════════════════════════════════════════");
        }
        catch (Exception ex)
        {
            AppendLog("");
            AppendLog("═══════════════════════════════════════════════════════════");
            AppendLog("UNEXPECTED ERROR");
            AppendLog("═══════════════════════════════════════════════════════════");
            AppendLog(ex.ToString());
            MessageBox.Show(
                $"An unexpected error occurred: {ex.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            // Reset UI
            _isOperationInProgress = false;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;

            if (InvokeRequired)
            {
                Invoke(() =>
                {
                    _progressBar.Style = ProgressBarStyle.Continuous;
                    _progressBar.Value = 0;
                    _cancelButton.Enabled = false;
                    _browseProjectButton.Enabled = true;
                    _browseZipButton.Enabled = true;
                    UpdatePublishButtonState();
                });
            }
            else
            {
                _progressBar.Style = ProgressBarStyle.Continuous;
                _progressBar.Value = 0;
                _cancelButton.Enabled = false;
                _browseProjectButton.Enabled = true;
                _browseZipButton.Enabled = true;
                UpdatePublishButtonState();
            }
        }
    }

    private void CancelButton_Click(object? sender, EventArgs e)
    {
        if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
        {
            AppendLog("");
            AppendLog("Cancellation requested...");
            _cancellationTokenSource.Cancel();
            _cancelButton.Enabled = false;
        }
    }

    private void UpdatePublishButtonState()
    {
        _publishButton.Enabled = !_isOperationInProgress
            && !string.IsNullOrEmpty(_selectedProjectPath)
            && !string.IsNullOrEmpty(_selectedZipPath);
    }

    private void AppendLog(string message)
    {
        if (InvokeRequired)
        {
            Invoke(() => AppendLog(message));
            return;
        }

        _logTextBox.AppendText(message + Environment.NewLine);
        _logTextBox.SelectionStart = _logTextBox.Text.Length;
        _logTextBox.ScrollToCaret();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellationTokenSource?.Dispose();
        }
        base.Dispose(disposing);
    }
}
