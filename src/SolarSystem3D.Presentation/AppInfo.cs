using System.Reflection;

namespace SolarSystem3D.App;

/// <summary>The app's name, version and page, for everything that shows them. The version is that of Directory.Build.props.</summary>
public static class AppInfo
{
    /// <summary>The name as the user sees it: the window's title, About and the messages.</summary>
    public const string DisplayName = "Qapow Solar System 3D";

    public const string Copyright = "© 2026 John M. Apolloni";

    public const string BuiltWith = "Built with Claude, an AI made by Anthropic";

    public const string ProjectPage = "https://github.com/johnovanni/SolarSystem3D";

    /// <summary>Such as "2.0.0".</summary>
    public static string Version { get; }

    /// <summary>The first seven characters of the commit that it was built from, or "" where that is not known.</summary>
    public static string Build { get; }

    static AppInfo()
    {
        // The SDK writes "2.0.0+" and the whole commit.
        string[] parts = (typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "").Split('+');
        Version = parts[0];
        Build = parts.Length > 1 && parts[1].Length >= 7 ? parts[1][..7] : "";
    }
}
