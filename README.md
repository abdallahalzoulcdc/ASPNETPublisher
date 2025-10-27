# ASP.NET Core Publisher - Windows Forms Application

A .NET 8 Windows Forms application that simplifies publishing ASP.NET Core projects and packaging them as ZIP archives.

## Features

- **Project Validation**: Automatically detects and validates ASP.NET Core Web SDK projects
- **Automated Publishing**: Publishes projects using a pre-configured publish profile with exact MSBuild properties
- **ZIP Packaging**: Compresses published output with optimal compression
- **Responsive UI**: All operations run asynchronously without blocking the UI
- **Cancellation Support**: Cancel long-running publish operations at any time
- **Detailed Logging**: Real-time MSBuild output displayed in the UI
- **Error Handling**: Comprehensive validation and error reporting

## Requirements

- .NET 8.0 SDK or later
- Windows operating system (Windows Forms)
- dotnet CLI must be available in PATH

## Architecture

The application follows a clean service-based architecture with clear separation of concerns:

### Services

#### `IProjectInspector`
Validates .csproj files to ensure they are ASP.NET Core Web SDK projects:
- Parses XML to check for `<Project Sdk="Microsoft.NET.Sdk.Web">`
- Extracts target framework information
- Provides detailed validation error messages

#### `IPublishService`
Orchestrates the dotnet publish process:
- Creates temporary publish profiles with exact MSBuild properties
- Executes `dotnet publish` with proper argument escaping
- Streams real-time stdout/stderr output to the UI
- Supports cancellation and timeouts (30 minutes default)
- Cleans up temporary files

#### `IZipService`
Creates ZIP archives from published output:
- Uses `System.IO.Compression.ZipFile` with optimal compression
- Excludes base directory (flat structure)
- Reports progress during compression
- Overwrites existing ZIP files

#### `ISystemDialogs`
Abstracts Windows Forms dialogs for testability:
- Open file dialogs
- Save file dialogs

## Publish Profile

The application generates a temporary publish profile with these exact properties:

```xml
<Project>
  <PropertyGroup>
    <DeleteExistingFiles>true</DeleteExistingFiles>
    <ExcludeApp_Data>false</ExcludeApp_Data>
    <LaunchSiteAfterPublish>true</LaunchSiteAfterPublish>
    <LastUsedBuildConfiguration>Release</LastUsedBuildConfiguration>
    <LastUsedPlatform>Any CPU</LastUsedPlatform>
    <PublishProvider>FileSystem</PublishProvider>
    <PublishUrl>__WILL_BE_SET_AT_RUNTIME__</PublishUrl>
    <WebPublishMethod>FileSystem</WebPublishMethod>
    <_TargetId>Folder</_TargetId>
    <SiteUrlToLaunchAfterPublish />
    <TargetFramework>net8.0</TargetFramework>
    <ProjectGuid>2d23ca49-1634-448f-abd4-e690c3996893</ProjectGuid>
    <SelfContained>false</SelfContained>
  </PropertyGroup>
</Project>
```

**Note**: Only `PublishUrl` is set at runtime to a temporary directory. All other properties match the specification exactly.

## Usage

1. **Launch the Application**
   ```bash
   dotnet run --project AspNetPublisher.WinForms
   ```

2. **Select a Project**
   - Click "Browse Project" and select an ASP.NET Core .csproj file
   - The application will validate the project and display framework information
   - Only valid Web SDK projects will enable the publish button

3. **Choose Output Location**
   - Click "Choose Output Zip" and select where to save the ZIP file
   - Default filename is based on the project name

4. **Publish & Zip**
   - Click "Publish & Zip" to start the process
   - Monitor real-time MSBuild output in the log window
   - Progress bar shows publish (marquee) and ZIP (determinate) phases
   - Click "Cancel" to abort the operation if needed

5. **Results**
   - Success: ZIP file created at selected location
   - Failure: Detailed error messages in log window
   - Re-run: Existing ZIP files are overwritten

## Project Structure

```
AspNetPublisher.WinForms/
├── AspNetPublisher.WinForms.csproj
├── Program.cs                      # Application entry point
├── MainForm.cs                     # Main UI form
└── Services/
    ├── IProjectInspector.cs        # Project validation interface
    ├── ProjectInspector.cs         # Project validation implementation
    ├── IPublishService.cs          # Publish orchestration interface
    ├── PublishService.cs           # Publish orchestration implementation
    ├── IZipService.cs              # ZIP creation interface
    ├── ZipService.cs               # ZIP creation implementation
    ├── ISystemDialogs.cs           # Dialog abstraction interface
    └── SystemDialogs.cs            # Dialog abstraction implementation
```

## Safety & Quality Features

### Security
- No shell execution (`UseShellExecute = false`)
- Proper path sanitization and validation
- Arguments passed safely to Process (no command injection)

### Robustness
- Timeout protection (30 minutes for publish)
- Cancellation token propagation throughout the stack
- Process tree termination on cancel
- Automatic cleanup of temporary directories
- Proper disposal of all resources

### User Experience
- UI stays responsive during all operations
- Real-time progress feedback
- Clear error messages
- Validation before operations
- Re-run support (overwrites previous output)

### Code Quality
- Nullable reference types enabled
- Service-based architecture (SOLID principles)
- Async/await throughout
- Proper exception handling
- Unit-testable service layer

## Testing

To test the application, you can use the included sample ASP.NET Core project:

```bash
# Create a test project
dotnet new webapi -n TestWebApi -f net8.0

# Use AspNetPublisher.WinForms to publish TestWebApi
# Select TestWebApi/TestWebApi.csproj
# Choose output location for ZIP
```

## Building

```bash
# Build the project
dotnet build AspNetPublisher.WinForms

# Run the application
dotnet run --project AspNetPublisher.WinForms

# Publish the application itself
dotnet publish AspNetPublisher.WinForms -c Release -o ./publish
```

## Troubleshooting

### "dotnet command not found"
Ensure the .NET 8 SDK is installed and `dotnet` is in your system PATH.

### "Project is not an ASP.NET Core Web SDK project"
The selected .csproj must have `<Project Sdk="Microsoft.NET.Sdk.Web">` in its root element.

### "Publish timed out"
Large projects may take longer than 30 minutes. Increase the timeout in `PublishService.cs`.

### "Access denied" when creating ZIP
Ensure you have write permissions to the selected output directory.

## License

This project is provided as-is for demonstration purposes.
