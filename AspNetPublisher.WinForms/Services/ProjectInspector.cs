using System.Xml.Linq;

namespace AspNetPublisher.WinForms.Services;

/// <summary>
/// Inspects .csproj files to validate they are ASP.NET Core Web SDK projects.
/// </summary>
public class ProjectInspector : IProjectInspector
{
    public async Task<ProjectInspectionResult> InspectProjectAsync(
        string csprojPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(csprojPath))
            {
                return new ProjectInspectionResult(false, false, null, "Project path is empty.");
            }

            if (!File.Exists(csprojPath))
            {
                return new ProjectInspectionResult(false, false, null, "Project file does not exist.");
            }

            if (!csprojPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                return new ProjectInspectionResult(false, false, null, "File is not a .csproj file.");
            }

            // Load and parse the project file
            XDocument doc;
            await using (var stream = File.OpenRead(csprojPath))
            {
                doc = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
            }

            var projectElement = doc.Element("Project");
            if (projectElement == null)
            {
                return new ProjectInspectionResult(false, false, null, "Invalid project file: missing Project element.");
            }

            // Check for Web SDK (case-insensitive)
            var sdkAttribute = projectElement.Attribute("Sdk");
            var isWebSdk = sdkAttribute?.Value?.Equals("Microsoft.NET.Sdk.Web", StringComparison.OrdinalIgnoreCase) == true;

            // Extract target framework
            var targetFramework = projectElement
                .Descendants("TargetFramework")
                .FirstOrDefault()?.Value;

            if (!isWebSdk)
            {
                return new ProjectInspectionResult(
                    false,
                    false,
                    targetFramework,
                    $"Project is not an ASP.NET Core Web SDK project. Found SDK: {sdkAttribute?.Value ?? "none"}");
            }

            return new ProjectInspectionResult(
                true,
                true,
                targetFramework,
                null);
        }
        catch (Exception ex)
        {
            return new ProjectInspectionResult(
                false,
                false,
                null,
                $"Error inspecting project: {ex.Message}");
        }
    }
}
