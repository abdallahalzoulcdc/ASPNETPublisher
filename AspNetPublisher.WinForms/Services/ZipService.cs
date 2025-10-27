using System.IO.Compression;

namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service for creating ZIP archives from directories.
/// </summary>
public class ZipService : IZipService
{
    public async Task<ZipResult> CreateZipAsync(
        string sourceDirectory,
        string zipFilePath,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory) || !Directory.Exists(sourceDirectory))
            {
                return new ZipResult(false, "Source directory does not exist.");
            }

            if (string.IsNullOrWhiteSpace(zipFilePath))
            {
                return new ZipResult(false, "ZIP file path is empty.");
            }

            // Ensure directory exists
            var zipDirectory = Path.GetDirectoryName(zipFilePath);
            if (!string.IsNullOrEmpty(zipDirectory) && !Directory.Exists(zipDirectory))
            {
                Directory.CreateDirectory(zipDirectory);
            }

            // Delete existing zip if present (re-run scenario)
            if (File.Exists(zipFilePath))
            {
                File.Delete(zipFilePath);
            }

            // Create ZIP in a background task
            await Task.Run(() =>
            {
                // Report progress start
                progress?.Report(0);

                // Create the ZIP file
                ZipFile.CreateFromDirectory(
                    sourceDirectory,
                    zipFilePath,
                    CompressionLevel.Optimal,
                    includeBaseDirectory: false);

                // Report progress complete
                progress?.Report(100);
            }, cancellationToken);

            return new ZipResult(true, null);
        }
        catch (OperationCanceledException)
        {
            return new ZipResult(false, "ZIP creation was cancelled.");
        }
        catch (Exception ex)
        {
            return new ZipResult(false, $"Failed to create ZIP: {ex.Message}");
        }
    }
}
