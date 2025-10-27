using System.Diagnostics;
using System.Text;

namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service that publishes ASP.NET Core projects using dotnet CLI.
/// </summary>
public class PublishService : IPublishService
{
    private const int PublishTimeoutMinutes = 30;

    public async Task<PublishResult> PublishAsync(
        string csprojPath,
        string publishUrl,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        string? tempPubXmlPath = null;

        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(csprojPath) || !File.Exists(csprojPath))
            {
                return new PublishResult(false, string.Empty, "Project file does not exist.");
            }

            if (string.IsNullOrWhiteSpace(publishUrl))
            {
                return new PublishResult(false, string.Empty, "Publish URL is empty.");
            }

            // Ensure publish directory exists and is empty (DeleteExistingFiles behavior)
            if (Directory.Exists(publishUrl))
            {
                progress?.Report($"Clearing existing publish directory: {publishUrl}");
                Directory.Delete(publishUrl, recursive: true);
            }
            Directory.CreateDirectory(publishUrl);

            // Create temporary publish profile
            tempPubXmlPath = CreateTempPublishProfile(publishUrl);
            progress?.Report($"Created temporary publish profile: {tempPubXmlPath}");

            // Execute dotnet publish
            progress?.Report($"Starting publish process...");
            progress?.Report($"Command: dotnet publish \"{csprojPath}\" -c Release /p:PublishProfile=\"{tempPubXmlPath}\"");
            progress?.Report(string.Empty);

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

            using var process = new Process { StartInfo = startInfo };
            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            process.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    outputBuilder.AppendLine(e.Data);
                    progress?.Report(e.Data);
                }
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    errorBuilder.AppendLine(e.Data);
                    progress?.Report($"ERROR: {e.Data}");
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // Wait for completion with timeout and cancellation support
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(PublishTimeoutMinutes));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            try
            {
                await process.WaitForExitAsync(linkedCts.Token);
            }
            catch (OperationCanceledException)
            {
                // Kill the process
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                        progress?.Report("Publish process was cancelled.");
                    }
                }
                catch { /* Best effort */ }

                if (timeoutCts.IsCancellationRequested)
                {
                    return new PublishResult(false, publishUrl, $"Publish timed out after {PublishTimeoutMinutes} minutes.");
                }

                return new PublishResult(false, publishUrl, "Publish was cancelled by user.");
            }

            progress?.Report(string.Empty);
            progress?.Report($"Process exited with code: {process.ExitCode}");

            if (process.ExitCode != 0)
            {
                var errorMessage = errorBuilder.Length > 0
                    ? errorBuilder.ToString()
                    : outputBuilder.ToString();

                return new PublishResult(
                    false,
                    publishUrl,
                    $"Publish failed with exit code {process.ExitCode}.{Environment.NewLine}{errorMessage}");
            }

            // Verify output exists
            if (!Directory.Exists(publishUrl) || !Directory.EnumerateFileSystemEntries(publishUrl).Any())
            {
                return new PublishResult(
                    false,
                    publishUrl,
                    "Publish completed but no output was generated.");
            }

            progress?.Report("Publish completed successfully!");
            return new PublishResult(true, publishUrl, null);
        }
        catch (Exception ex)
        {
            progress?.Report($"Exception during publish: {ex.Message}");
            return new PublishResult(false, publishUrl ?? string.Empty, $"Exception: {ex.Message}");
        }
        finally
        {
            // Clean up temporary publish profile
            if (tempPubXmlPath != null && File.Exists(tempPubXmlPath))
            {
                try
                {
                    File.Delete(tempPubXmlPath);
                }
                catch { /* Best effort cleanup */ }
            }
        }
    }

    private static string CreateTempPublishProfile(string publishUrl)
    {
        var tempPath = Path.GetTempPath();
        var tempFileName = $"TempPublishProfile_{Guid.NewGuid():N}.pubxml";
        var tempPubXmlPath = Path.Combine(tempPath, tempFileName);

        // Create the exact publish profile as specified
        var pubXmlContent = $@"<Project>
  <PropertyGroup>
    <DeleteExistingFiles>true</DeleteExistingFiles>
    <ExcludeApp_Data>false</ExcludeApp_Data>
    <LaunchSiteAfterPublish>true</LaunchSiteAfterPublish>
    <LastUsedBuildConfiguration>Release</LastUsedBuildConfiguration>
    <LastUsedPlatform>Any CPU</LastUsedPlatform>
    <PublishProvider>FileSystem</PublishProvider>
    <PublishUrl>{publishUrl}</PublishUrl>
    <WebPublishMethod>FileSystem</WebPublishMethod>
    <_TargetId>Folder</_TargetId>
    <SiteUrlToLaunchAfterPublish />
    <TargetFramework>net8.0</TargetFramework>
    <ProjectGuid>2d23ca49-1634-448f-abd4-e690c3996893</ProjectGuid>
    <SelfContained>false</SelfContained>
  </PropertyGroup>
</Project>";

        File.WriteAllText(tempPubXmlPath, pubXmlContent);
        return tempPubXmlPath;
    }
}
