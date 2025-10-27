namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Service for inspecting and validating ASP.NET Core projects.
/// </summary>
public interface IProjectInspector
{
    /// <summary>
    /// Inspects a .csproj file and returns project information.
    /// </summary>
    Task<ProjectInspectionResult> InspectProjectAsync(string csprojPath, CancellationToken cancellationToken = default);
}

public record ProjectInspectionResult(
    bool IsValid,
    bool IsWebSdk,
    string? TargetFramework,
    string? ErrorMessage);
