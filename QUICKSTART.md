# Quick Start Guide

## Building and Running AspNetPublisher.WinForms

### Prerequisites
- .NET 8.0 SDK installed
- Windows OS (for Windows Forms)

### Build the Application

```bash
cd AspNetPublisher.WinForms
dotnet build
```

### Run the Application

```bash
dotnet run --project AspNetPublisher.WinForms
```

## Testing with the Sample Project

### Step 1: Use the Included Test Project

The repository includes a sample ASP.NET Core Web API project at `TestWebApi/TestWebApi.csproj` that you can use to test the publisher.

### Step 2: Launch AspNetPublisher.WinForms

1. Run the WinForms application
2. Click "Browse Project"
3. Navigate to `TestWebApi/TestWebApi.csproj`
4. The app will validate and show: "✓ ASP.NET Core Web SDK | Target Framework: net8.0"

### Step 3: Choose Output Location

1. Click "Choose Output Zip"
2. Select where to save the ZIP file (e.g., `C:\Temp\TestWebApi-publish.zip`)

### Step 4: Publish

1. Click "Publish & Zip"
2. Watch the log window for real-time MSBuild output
3. Wait for completion (success message box will appear)
4. Your ZIP file is ready!

## What Happens During Publish

1. **Validation**: The app checks that the .csproj is a valid ASP.NET Core Web SDK project
2. **Temp Directory**: Creates a temporary publish directory (e.g., `%TEMP%\AspNetPublish_{guid}`)
3. **Publish Profile**: Generates a `.pubxml` file with exact MSBuild properties in %TEMP%
4. **dotnet publish**: Executes `dotnet publish` with the temporary profile
5. **ZIP Creation**: Compresses the publish output with optimal compression
6. **Cleanup**: Removes temporary directories and files
7. **Result**: ZIP file at your chosen location

## Command Line Equivalent

The application essentially executes:

```bash
dotnet publish "YourProject.csproj" -c Release /p:PublishProfile="TempProfile.pubxml"
```

With this publish profile:

```xml
<Project>
  <PropertyGroup>
    <DeleteExistingFiles>true</DeleteExistingFiles>
    <ExcludeApp_Data>false</ExcludeApp_Data>
    <LaunchSiteAfterPublish>true</LaunchSiteAfterPublish>
    <LastUsedBuildConfiguration>Release</LastUsedBuildConfiguration>
    <LastUsedPlatform>Any CPU</LastUsedPlatform>
    <PublishProvider>FileSystem</PublishProvider>
    <PublishUrl>%TEMP%\AspNetPublish_xyz\</PublishUrl>
    <WebPublishMethod>FileSystem</WebPublishMethod>
    <_TargetId>Folder</_TargetId>
    <SiteUrlToLaunchAfterPublish />
    <TargetFramework>net8.0</TargetFramework>
    <ProjectGuid>2d23ca49-1634-448f-abd4-e690c3996893</ProjectGuid>
    <SelfContained>false</SelfContained>
  </PropertyGroup>
</Project>
```

Then creates a ZIP from the publish output.

## Troubleshooting

### Non-Web SDK Project Error
**Error**: "Project is not an ASP.NET Core Web SDK project"

**Solution**: Ensure your .csproj has:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

Not:
```xml
<Project Sdk="Microsoft.NET.Sdk">
```

### Publish Fails
Check the log window for MSBuild errors. Common issues:
- Missing dependencies
- Compilation errors
- Network issues (if restoring packages)

### Cancel Not Working
The cancel button kills the dotnet publish process. If it appears unresponsive, wait a few seconds for process termination.

## Creating Your Own Test Project

```bash
# Web API
dotnet new webapi -n MyTestApi -f net8.0

# MVC Web App
dotnet new mvc -n MyTestWeb -f net8.0

# Blazor Server
dotnet new blazorserver -n MyBlazorApp -f net8.0

# Razor Pages
dotnet new webapp -n MyRazorApp -f net8.0
```

All of these project types use `Microsoft.NET.Sdk.Web` and will work with AspNetPublisher.WinForms.
