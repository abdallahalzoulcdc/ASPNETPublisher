namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service for publishing ASP.NET Core projects.
/// </summary>
public interface IPublishService
{
    /// <summary>
    /// Publishes a project using the specified publish profile.
    /// </summary>
    Task<PublishResult> PublishAsync(
        string csprojPath,
        string publishUrl,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}

public record PublishResult(
    bool Success,
    string PublishDirectory,
    string? ErrorMessage);
