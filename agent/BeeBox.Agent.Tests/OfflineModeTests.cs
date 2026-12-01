using System.Text.Json;
using BeeBox.Agent;
using Xunit;

public class OfflineModeTests
{
    [Fact]
    public void LoadingConfigStripsNetworkSettingsAndFiltersRemoteWidgets()
    {
        var path = Path.Combine(Path.GetTempPath(), $"beeboxagent-offline-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """
            {
              "updates": { "auto": true },
              "lan": { "enabled": true },
              "weather": { "city": "Tallinn", "lat": 59.4, "lon": 24.7 },
              "ping": { "host": "example.com" },
              "feeds": [{ "name": "Remote feed", "url": "https://example.com/feed.xml" }],
              "calendars": [{ "name": "Remote calendar", "url": "https://example.com/calendar.ics" }],
              "shortcuts": [
                { "id": "web", "label": "Web", "cmd": "https://example.com" },
                { "id": "local", "label": "Local", "cmd": "builtin:lock" }
              ],
              "pages": [{
                "id": "local",
                "title": "Local",
                "widgets": [
                  { "id": "clock", "type": "clock" },
                  { "id": "media", "type": "media" },
                  { "id": "shortcuts", "type": "shortcuts" },
                  { "id": "button", "type": "button" },
                  { "id": "photos", "type": "photos" },
                  { "id": "note", "type": "note" },
                  { "id": "checklist", "type": "checklist" },
                  { "id": "battery", "type": "battery" },
                  { "id": "forecast", "type": "forecast" },
                  { "id": "ping", "type": "stat", "options": { "metric": "ping" } }
                ]
              }]
            }
            """);

        try
        {
            var config = JsonSerializer.Deserialize<AgentConfig>(File.ReadAllText(path), ConfigStore.ReadOpts)!;
            OfflineMode.ApplyConfig(config);

            Assert.False(config.Updates.Auto);
            Assert.False(config.Lan.Enabled);
            Assert.Equal("", config.Weather.City);
            Assert.Equal("", config.Ping.Host);
            Assert.Empty(config.Feeds);
            Assert.Empty(config.Calendars);
            Assert.Equal("builtin:lock", Assert.Single(config.Shortcuts).Cmd);

            var widgets = Assert.Single(config.Pages).Widgets!;
            Assert.Equal(["clock", "media", "shortcuts", "button", "photos", "note", "checklist", "battery", "stat"], widgets.Select(widget => widget.Type));
            Assert.Equal("cpu", widgets.Single(widget => widget.Type == "stat").Str("metric"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void OfflineWidgetAllowlistIncludesLocalWidgetsOnly()
    {
        Assert.True(Catalog.IsWidget("clock"));
        Assert.True(Catalog.IsWidget("stat"));
        Assert.True(OfflineMode.AllowsWidget("media"));
        Assert.True(OfflineMode.AllowsWidget("shortcuts"));
        Assert.True(OfflineMode.AllowsWidget("button"));
        Assert.True(OfflineMode.AllowsWidget("photos"));
        Assert.True(OfflineMode.AllowsWidget("note"));
        Assert.True(OfflineMode.AllowsWidget("checklist"));
        Assert.True(OfflineMode.AllowsWidget("battery"));
        Assert.True(OfflineMode.AllowsWidget("moon"));
        Assert.False(OfflineMode.AllowsWidget("forecast"));
        Assert.False(OfflineMode.AllowsWidget("sun"));
        Assert.False(OfflineMode.AllowsWidget("stocks"));

        var local = Assert.IsType<TemplateDef>(Catalog.Template("local"));
        Assert.Contains(local.Widgets, widget => widget.Type == "media");
        Assert.Contains(local.Widgets, widget => widget.Type == "shortcuts");
        Assert.Contains(local.Widgets, widget => widget.Type == "calendar");
        var personal = Assert.IsType<TemplateDef>(Catalog.Template("personal"));
        Assert.Contains(personal.Widgets, widget => widget.Type == "note");
        Assert.Contains(personal.Widgets, widget => widget.Type == "checklist");
        Assert.Contains(personal.Widgets, widget => widget.Type == "battery");
    }
}
