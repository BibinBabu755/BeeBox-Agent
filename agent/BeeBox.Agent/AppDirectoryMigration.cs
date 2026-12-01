namespace BeeBox.Agent;

internal static class AppDirectoryMigration
{
    internal static string Resolve(string parentDirectory, string appName, string legacyAppName)
    {
        var current = Path.Combine(parentDirectory, appName);
        var legacy = Path.Combine(parentDirectory, legacyAppName);
        if (!Directory.Exists(current) && Directory.Exists(legacy))
            Directory.Move(legacy, current);
        return current;
    }
}
