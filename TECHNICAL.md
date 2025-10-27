# Technical Documentation

## Architecture Overview

AspNetPublisher.WinForms follows a clean service-based architecture with clear separation of concerns.

### Design Principles

1. **Single Responsibility**: Each service has one clear purpose
2. **Dependency Injection**: Services are injected via constructor
3. **Interface Segregation**: Small, focused interfaces
4. **Testability**: All business logic is in testable services
5. **Async/Await**: All I/O operations are asynchronous
6. **Proper Disposal**: All resources are properly disposed

## Service Layer

### IProjectInspector / ProjectInspector

**Responsibility**: Validate .csproj files

**Implementation Details**:
- Uses `System.Xml.Linq.XDocument` for XML parsing
- Performs case-insensitive SDK attribute check
- Extracts `TargetFramework` from PropertyGroup
- Returns strongly-typed `ProjectInspectionResult` record
- All operations are async for consistency

**Key Logic**:
```csharp
var sdkAttribute = projectElement.Attribute("Sdk");
var isWebSdk = sdkAttribute?.Value?.Equals(
    "Microsoft.NET.Sdk.Web",
    StringComparison.OrdinalIgnoreCase) == true;
```

### IPublishService / PublishService

**Responsibility**: Execute dotnet publish with exact MSBuild properties

**Implementation Details**:

1. **Input Validation**: Checks file existence and non-empty paths
2. **Directory Management**: Implements `DeleteExistingFiles=true` by deleting the publish directory
3. **Temp Profile Creation**: Generates .pubxml in `%TEMP%` with exact properties
4. **Process Execution**:
   - No shell execution (`UseShellExecute = false`)
   - Redirects stdout and stderr
   - Streams output in real-time via `IProgress<string>`
5. **Timeout Protection**: 30-minute timeout with `CancellationTokenSource`
6. **Cancellation Support**: Kills process tree on cancellation
7. **Cleanup**: Deletes temporary .pubxml in finally block

**Security Considerations**:
- Arguments are passed directly to Process (no shell interpolation)
- Paths are quoted to handle spaces safely
- No user input goes into command line unescaped

**Process Configuration**:
```csharp
var startInfo = new ProcessStartInfo
{
    FileName = "dotnet",
    Arguments = $"publish \"{csprojPath}\" -c Release /p:PublishProfile=\"{tempPubXmlPath}\"",
    UseShellExecute = false,
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    CreateNoWindow = true,
    WorkingDirectory = Path.GetDirectoryName(csprojPath) ?? Environment.CurrentDirectory
};
```

**Cancellation Logic**:
```csharp
using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(30));
using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

await process.WaitForExitAsync(linkedCts.Token);
```

### IZipService / ZipService

**Responsibility**: Create ZIP archives from directories

**Implementation Details**:
- Uses `System.IO.Compression.ZipFile.CreateFromDirectory`
- `CompressionLevel.Optimal` for best compression
- `includeBaseDirectory: false` for flat structure (no parent folder in ZIP)
- Deletes existing ZIP before creating new one (re-run scenario)
- Reports progress via `IProgress<int>` (0% start, 100% complete)

**Why Task.Run**:
```csharp
await Task.Run(() =>
{
    ZipFile.CreateFromDirectory(
        sourceDirectory,
        zipFilePath,
        CompressionLevel.Optimal,
        includeBaseDirectory: false);
}, cancellationToken);
```
`ZipFile.CreateFromDirectory` is synchronous and CPU-intensive, so we offload it to a thread pool thread.

### ISystemDialogs / SystemDialogs

**Responsibility**: Abstract Windows Forms dialogs for testability

**Implementation Details**:
- Thin wrapper around `OpenFileDialog` and `SaveFileDialog`
- Returns `null` if user cancels
- Proper disposal with `using` statements

**Testability**: In unit tests, this interface can be mocked to simulate user selections without showing actual dialogs.

## UI Layer (MainForm)

### Initialization

The form is constructed with dependency injection:
```csharp
public MainForm(
    IProjectInspector projectInspector,
    IPublishService publishService,
    IZipService zipService,
    ISystemDialogs systemDialogs)
```

### Control Layout

Uses `TableLayoutPanel` for responsive layout:
- Row 0: Project path textbox + Browse button
- Row 1: ZIP path textbox + Browse button
- Row 2: Project info label (validation results)
- Row 3: Publish & Zip button (large, bold)
- Row 4: Progress bar (marquee for publish, determinate for ZIP)
- Row 5: Log textbox (multiline, read-only, auto-scroll)
- Row 6: Cancel button

### Event Handling

All event handlers follow this pattern:
1. Check `_isOperationInProgress` flag
2. Show dialogs or start operations
3. Update UI state
4. Execute async operations
5. Report progress via `IProgress<T>`
6. Marshal to UI thread with `Invoke` when needed
7. Update UI state in finally block

### Async Operation Pattern

```csharp
private async void PublishButton_Click(object? sender, EventArgs e)
{
    _isOperationInProgress = true;
    _cancellationTokenSource = new CancellationTokenSource();

    try
    {
        // Disable UI
        _publishButton.Enabled = false;
        _cancelButton.Enabled = true;

        // Execute async work
        var result = await _publishService.PublishAsync(
            _selectedProjectPath,
            tempPublishDir,
            progress,
            _cancellationTokenSource.Token);

        // Handle result
    }
    finally
    {
        // Re-enable UI
        _isOperationInProgress = false;
        _cancellationTokenSource?.Dispose();
        UpdatePublishButtonState();
    }
}
```

### Thread Marshalling

The `IProgress<string>` implementation marshals to the UI thread:
```csharp
var progress = new Progress<string>(message =>
{
    if (InvokeRequired)
        Invoke(() => AppendLog(message));
    else
        AppendLog(message);
});
```

This ensures thread-safe UI updates from background operations.

### State Management

Key state variables:
- `_isOperationInProgress`: Prevents concurrent operations
- `_cancellationTokenSource`: Enables cancellation
- `_selectedProjectPath`: Current project path
- `_selectedZipPath`: Current output ZIP path

Button states:
- Browse buttons: Disabled during operations
- Publish button: Enabled only when both paths are valid and no operation in progress
- Cancel button: Enabled only during operations

## Program Entry Point

Simple composition root:
```csharp
[STAThread]
static void Main()
{
    ApplicationConfiguration.Initialize();

    var projectInspector = new ProjectInspector();
    var publishService = new PublishService();
    var zipService = new ZipService();
    var systemDialogs = new SystemDialogs();

    var mainForm = new MainForm(
        projectInspector,
        publishService,
        zipService,
        systemDialogs);

    Application.Run(mainForm);
}
```

**Note**: For larger applications, consider using a DI container like `Microsoft.Extensions.DependencyInjection`.

## Error Handling Strategy

### Validation Errors
- Caught early (file existence, SDK type)
- Displayed in UI with clear messages
- Prevent operations from starting

### Runtime Errors
- Caught in service methods
- Returned as `Result` objects (Success flag + Error message)
- Displayed to user via MessageBox + log window

### Exceptions
- Caught at highest level (event handlers)
- Logged with full exception details
- Shown to user with friendly message

### Cancellation
- Treated as normal flow (not exceptions in most cases)
- Properly propagated through cancellation tokens
- UI recovers gracefully

## Resource Management

### IDisposable Pattern

Key disposable resources:
- `CancellationTokenSource`: Disposed in MainForm.Dispose
- `Process`: Using statement in PublishService
- File streams: Using statements throughout
- Temp directories: Try/finally cleanup

### Cleanup Flow

1. **Temp publish directory**: Deleted in finally block of PublishButton_Click
2. **Temp .pubxml file**: Deleted in finally block of PublishAsync
3. **Process resources**: Disposed automatically by using statement
4. **CancellationTokenSource**: Disposed when form closes

## Testing Strategy

### Unit Testing Services

Services have minimal dependencies and are easily testable:

```csharp
[Fact]
public async Task ProjectInspector_ValidWebSdkProject_ReturnsSuccess()
{
    // Arrange
    var inspector = new ProjectInspector();
    var tempFile = CreateTempWebProject();

    // Act
    var result = await inspector.InspectProjectAsync(tempFile);

    // Assert
    Assert.True(result.IsValid);
    Assert.True(result.IsWebSdk);
}
```

### Integration Testing

For integration tests:
1. Create real .csproj files
2. Run actual dotnet publish
3. Verify ZIP contents
4. Clean up temp files

### UI Testing

For UI tests, mock the services:
```csharp
var mockPublishService = new Mock<IPublishService>();
mockPublishService
    .Setup(x => x.PublishAsync(It.IsAny<string>(), ...))
    .ReturnsAsync(new PublishResult(true, "/temp/dir", null));

var form = new MainForm(
    mockProjectInspector.Object,
    mockPublishService.Object,
    mockZipService.Object,
    mockSystemDialogs.Object);
```

## Performance Considerations

### Async I/O
All file operations and process execution are async, keeping the UI responsive.

### Background Work
Heavy operations (publish, ZIP) run on background threads via Task.Run or Process.

### Memory
- XML parsing uses streaming where possible
- Process output is streamed, not buffered in memory
- Large ZIPs are created directly by System.IO.Compression (no memory buffering)

### Progress Reporting
- Real-time streaming of MSBuild output
- Progress bar updates on UI thread
- No performance impact from logging

## Extension Points

### Adding New Services

1. Define interface in `Services/` folder
2. Implement service class
3. Inject into MainForm constructor
4. Use in event handlers

### Customizing Publish Profile

Modify `CreateTempPublishProfile` method in `PublishService.cs`:
```csharp
private static string CreateTempPublishProfile(string publishUrl)
{
    var pubXmlContent = $@"<Project>
      <PropertyGroup>
        <!-- Add or modify properties here -->
      </PropertyGroup>
    </Project>";
    // ...
}
```

### Supporting Other Project Types

Modify `ProjectInspector.cs` to accept other SDK types:
```csharp
var isWebSdk = sdkAttribute?.Value?.Equals("Microsoft.NET.Sdk.Web", ...) == true
    || sdkAttribute?.Value?.Equals("Microsoft.NET.Sdk.BlazorWebAssembly", ...) == true;
```

## Security Best Practices

1. **No Shell Execution**: `UseShellExecute = false`
2. **Quoted Paths**: All paths in arguments are quoted
3. **No Command Injection**: Arguments passed to Process, not shell
4. **Input Validation**: All paths validated before use
5. **Temp Directory**: Uses secure temp paths from OS
6. **No Secrets**: No credentials or secrets in code

## Known Limitations

1. **Windows Only**: Windows Forms requires Windows
2. **dotnet CLI Required**: Must be in PATH
3. **Single Operation**: Cannot run multiple publishes concurrently
4. **Fixed Timeout**: 30-minute timeout is hardcoded
5. **No Incremental Publishing**: Always full publish (DeleteExistingFiles=true)

## Future Enhancements

Possible improvements:
- Support for custom publish profiles
- Configuration file for timeout, compression level, etc.
- Multiple project batch publishing
- Publish history tracking
- Custom MSBuild properties via UI
- Support for self-contained publishes
- Framework-dependent vs self-contained toggle
