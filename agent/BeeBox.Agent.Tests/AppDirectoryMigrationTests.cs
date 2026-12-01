using BeeBox.Agent;
using Xunit;

public sealed class AppDirectoryMigrationTests
{
    [Fact]
    public void MovesLegacyDirectoryAndPreservesItsContents()
    {
        var root = Path.Combine(Path.GetTempPath(), $"beebox-migration-{Guid.NewGuid():N}");
        var legacy = Path.Combine(root, "PhoneBox");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "config.json"), "saved");

        try
        {
            var current = AppDirectoryMigration.Resolve(root, "BeeBox Agent", "PhoneBox");

            Assert.Equal("saved", File.ReadAllText(Path.Combine(current, "config.json")));
            Assert.False(Directory.Exists(legacy));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void KeepsLegacyDirectoryWhenBeeBoxDirectoryAlreadyExists()
    {
        var root = Path.Combine(Path.GetTempPath(), $"beebox-migration-{Guid.NewGuid():N}");
        var current = Path.Combine(root, "BeeBox Agent");
        var legacy = Path.Combine(root, "PhoneBox");
        Directory.CreateDirectory(current);
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(current, "config.json"), "current");
        File.WriteAllText(Path.Combine(legacy, "config.json"), "legacy");

        try
        {
            Assert.Equal(current, AppDirectoryMigration.Resolve(root, "BeeBox Agent", "PhoneBox"));
            Assert.Equal("current", File.ReadAllText(Path.Combine(current, "config.json")));
            Assert.Equal("legacy", File.ReadAllText(Path.Combine(legacy, "config.json")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
