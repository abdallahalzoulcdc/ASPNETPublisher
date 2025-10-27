namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service for creating ZIP archives.
/// </summary>
public interface IZipService
{
    /// <summary>
    /// Creates a ZIP archive from a directory.
    /// </summary>
    Task<ZipResult> CreateZipAsync(
        string sourceDirectory,
        string zipFilePath,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}

public record ZipResult(
    bool Success,
    string? ErrorMessage);
