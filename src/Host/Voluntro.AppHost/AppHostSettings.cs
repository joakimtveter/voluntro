namespace Voluntro.AppHost;

/// <summary>The AppHost's own configuration keys, also passed by the smoke test as <c>--{key}=value</c>.</summary>
public static class AppHostSettings
{
    /// <summary>Whether Postgres keeps its data in a volume. Default <c>true</c>; the smoke test sets <c>false</c>.</summary>
    public const string UseDataVolume = "Voluntro:UseDataVolume";
}
