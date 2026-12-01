using System.Net;

namespace BeeBox.Agent;

internal static class OfflineMode
{
    private static readonly HashSet<string> AllowedWidgets = new(StringComparer.Ordinal)
    {
        "analog", "battery", "batteries", "breathe", "button", "calendar", "chart", "checklist", "clock",
        "countdown", "counter", "focushistory", "gauge", "gpu", "label", "media", "meters", "moon", "note",
        "onair", "photos", "pomodoro", "processes", "progress", "quote", "shortcuts", "spectrum", "stat",
        "stopwatch", "timer", "topprocs", "volume", "water-intake", "worldclock",
    };

    private static readonly IWebProxy LoopbackOnlyProxy = new LocalProxy();
    private static volatile bool _enabled;

    internal static bool Enabled => _enabled;

    internal static bool AllowsWidget(string type) => AllowedWidgets.Contains(type);

    internal static void ApplyNetworkPolicy()
    {
        _enabled = true;
        HttpClient.DefaultProxy = LoopbackOnlyProxy;
    }

    internal static void ThrowIfNetworkDisabled()
    {
        if (Enabled)
            throw new HttpRequestException("External network access is disabled in this offline edition.");
    }

    internal static void ApplyConfig(AgentConfig config)
    {
        config.Updates.Auto = false;
        config.Lan.Enabled = false;
        config.Ping.Host = "";
        config.Weather.City = "";
        config.Weather.Lat = 0;
        config.Weather.Lon = 0;
        config.CodexBar.Providers = [];
        config.Stocks = [];
        config.Calendars = [];
        config.Feeds = [];
        config.Rules = [];
        config.Controls.Actions = [];
        config.Controls.Profiles = [];
        config.Controls.PlexUrl = null;
        config.Controls.PlexToken = null;
        config.Claude.PhoneApprovals = false;
        config.Claude.ShareSessionTitles = false;
        config.Claude.ShareConversation = false;
        config.Claude.ReplyOnStop = false;
        config.Claude.AnswerQuestions = false;
        config.Claude.TypedAnswers = false;
        config.Claude.WatchWsl = false;
        config.Claude.ExtraCredentialDirs = [];
        config.WorkBuddy.Sessions = false;
        config.WorkBuddy.PhoneApprovals = false;
        config.Cursor.Sessions = false;
        config.Cursor.WatchWsl = false;
        config.Cursor.PhoneApprovals = false;
        config.Pi.Sessions = false;
        config.Pi.PhoneApprovals = false;
        config.GentleShell.Sessions = false;
        config.GentleShell.PhoneApprovals = false;
        config.Antigravity.Sessions = false;
        config.OpenCode.Sessions = false;
        config.OpenCode.PhoneApprovals = false;
        config.Bridge.Clipboard = false;
        config.Bridge.Notifications = false;
        config.Bridge.CopyCodes = false;
        config.LlamaSwap.Url = "";
        config.Photos.Source = "folder";
        config.Photos.ImmichUrl = "";
        config.Photos.ImmichKey = "";
        config.Photos.ImmichAlbum = "";
        config.Photos.ImmichAlbumName = "";
        config.Cameras.Sources = [];
        config.HomeAssistant.Url = null;
        config.HomeAssistant.Token = null;
        config.Obs.Enabled = false;
        config.Discord.Enabled = false;
        config.Discord.ClientId = null;
        config.Discord.ClientSecret = null;
        config.Steam.Enabled = false;
        config.Steam.SteamId = null;
        config.Steam.ApiKey = null;
        config.Slack.Token = null;
        config.Mqtt.Enabled = false;
        config.Mqtt.Host = null;
        config.PhoneMic.Enabled = false;
        config.Charge.Enabled = false;

        config.Shortcuts = config.Shortcuts
            .Where(s => !IsWebAddress(s.Cmd) && !IsWebAddress(s.OffCmd))
            .ToList();

        foreach (var page in config.Pages)
        {
            page.Widgets = (page.Widgets ?? [])
                .Where(w => AllowsWidget(w.Type))
                .ToList();
            foreach (var widget in page.Widgets)
            {
                if (widget.Type == "clock")
                {
                    widget.Set("status", false);
                    widget.Set("weather", false);
                }
                if (widget.Type == "stat" && widget.Str("metric") == "ping")
                    widget.Set("metric", "cpu");
                if (widget.Type == "gauge" && widget.Str("metric") == "ping")
                    widget.Set("metric", "cpu");
                if (widget.Type == "chart" && widget.Opt("metrics") is { ValueKind: System.Text.Json.JsonValueKind.Array } metrics)
                {
                    var kept = metrics.EnumerateArray()
                        .Where(m => m.ValueKind == System.Text.Json.JsonValueKind.String && m.GetString() != "ping")
                        .Select(m => m.GetString())
                        .ToArray();
                    widget.Set("metrics", kept.Length > 0 ? kept : ["cpu"]);
                }
            }
        }

        config.Pages = config.Pages.Where(p => p.Widgets is { Count: > 0 }).ToList();
        if (config.Pages.Count == 0)
        {
            var home = Catalog.Template("home") ?? throw new InvalidOperationException("The offline Home template is missing.");
            config.Pages =
            [
                new PageConfig
                {
                    Id = "home",
                    Title = home.Title,
                    Icon = home.Icon,
                    Widgets = home.Widgets.Select((w, i) =>
                    {
                        var widget = w.Clone();
                        widget.Id = $"offline-{i + 1}";
                        return widget;
                    }).ToList(),
                },
            ];
        }

        var pageIds = config.Pages.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var phone in config.Phones)
        {
            phone.Pages = phone.Pages?.Where(pageIds.Contains).ToList();
            if (phone.Pages is { Count: 0 }) phone.Pages = null;
            if (phone.HomePage is not null && !pageIds.Contains(phone.HomePage)) phone.HomePage = null;
        }
        if (config.Display.HomePage is not null && !pageIds.Contains(config.Display.HomePage))
            config.Display.HomePage = null;
    }

    internal static bool IsWebAddress(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private sealed class LocalProxy : IWebProxy
    {
        private static readonly Uri BlockedProxy = new("http://127.0.0.1:1");

        public ICredentials? Credentials { get; set; }

        public Uri GetProxy(Uri destination) => destination.IsLoopback ? destination : BlockedProxy;

        public bool IsBypassed(Uri host) => host.IsLoopback;
    }
}
