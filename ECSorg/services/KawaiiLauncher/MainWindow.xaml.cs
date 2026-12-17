using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace KawaiiLauncher;

public partial class MainWindow : Window
{
    private static readonly Uri SiteUri = new("https://kwi.us.ci/index.html");
    private static readonly string SettingsFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "KawaiiLauncher",
        "settings.json");
    private readonly DiscordRichPresenceClient _discord = new();
    private readonly DispatcherTimer _discordRetryTimer;
    private readonly LauncherSettings _settings;
    private bool _discordConnectionInProgress;

    public MainWindow()
    {
        InitializeComponent();
        _settings = LoadSettings();
        DiscordApplicationIdBox.Text = _settings.DiscordApplicationId;
        DiscordImageKeyBox.Text = _settings.DiscordImageKey;
        _discordRetryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _discordRetryTimer.Tick += async (_, _) => await ConnectDiscordAsync(showErrors: false);
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KawaiiLauncher",
                "WebView2");
            Directory.CreateDirectory(userDataFolder);
            var environment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder,
                options: null);
            await Browser.EnsureCoreWebView2Async(environment);
            Browser.CoreWebView2.NavigationStarting += Browser_NavigationStarting;
            Browser.CoreWebView2.NewWindowRequested += Browser_NewWindowRequested;
            Browser.Source = SiteUri;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Could not open Kawaii. Check that the site and its Cloudflare Tunnel are online.\n\n{exception.Message}",
                "Kawaii Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        _discordRetryTimer.Start();
        await ConnectDiscordAsync(showErrors: false);
    }

    private void Browser_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
            return;

        if (uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals(SiteUri.Host, StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;
        OpenExternal(uri);
    }

    private void Browser_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri))
            OpenExternal(uri);
    }

    private static void OpenExternal(Uri uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Could not open the external link: {exception.Message}",
                "Kawaii Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoBack)
            Browser.GoBack();
    }

    private void Forward_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CanGoForward)
            Browser.GoForward();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Browser.Reload();
    }

    private async void ConnectDiscord_Click(object sender, RoutedEventArgs e)
    {
        var applicationId = DiscordApplicationIdBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(applicationId))
        {
            PresenceStatus.Text = "Enter the public Discord Application ID first.";
            return;
        }

        try
        {
            _settings.DiscordApplicationId = applicationId;
            _settings.DiscordImageKey = DiscordImageKeyBox.Text.Trim();
            SaveSettings();
        }
        catch (Exception exception)
        {
            PresenceStatus.Text = $"Could not save Discord settings: {exception.Message}";
            return;
        }

        await ConnectDiscordAsync(showErrors: true);
    }

    private async Task ConnectDiscordAsync(bool showErrors)
    {
        var applicationId = _settings.DiscordApplicationId.Trim();
        if (string.IsNullOrWhiteSpace(applicationId) || _discord.IsConnected || _discordConnectionInProgress)
            return;

        if (!ulong.TryParse(applicationId, out _))
        {
            PresenceStatus.Text = "The Discord Application ID must contain only digits.";
            return;
        }

        _discordConnectionInProgress = true;
        PresenceStatus.Text = "Connecting to Discord...";
        try
        {
            await _discord.ConnectAsync(applicationId, _settings.DiscordImageKey);
            PresenceStatus.Text = "Playing Kawaii — Discord Rich Presence is active.";
        }
        catch (Exception exception)
        {
            PresenceStatus.Text = showErrors
                ? $"Discord unavailable; retrying automatically: {exception.Message}"
                : "Waiting for Discord; presence will reconnect automatically.";
        }
        finally
        {
            _discordConnectionInProgress = false;
        }
    }

    private static LauncherSettings LoadSettings()
    {
        if (!File.Exists(SettingsFilePath))
            return new LauncherSettings();

        try
        {
            return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(SettingsFilePath))
                ?? throw new JsonException("The launcher settings file is empty.");
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                $"Could not load launcher settings: {exception.Message}",
                "Kawaii Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return new LauncherSettings();
        }
    }

    private void SaveSettings()
    {
        var directory = Path.GetDirectoryName(SettingsFilePath)
            ?? throw new InvalidOperationException("The launcher settings folder is unavailable.");
        Directory.CreateDirectory(directory);
        File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(_settings, new JsonSerializerOptions
        {
            WriteIndented = true,
        }));
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _discordRetryTimer.Stop();
        _discord.Dispose();
    }

    private sealed class LauncherSettings
    {
        public string DiscordApplicationId { get; set; } = string.Empty;
        public string DiscordImageKey { get; set; } = string.Empty;
    }
}
