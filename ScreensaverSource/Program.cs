using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;

namespace VideoScreensaver;

public class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        string mode = "c";

        if (args.Length > 0)
        {
            string arg = args[0].ToLower().TrimStart('/').TrimStart('-');
            if (arg.StartsWith("s"))
                mode = "s";
            else if (arg.StartsWith("c"))
                mode = "c";
            else if (arg.StartsWith("p"))
                mode = "p";
        }

        switch (mode)
        {
            case "c":
                System.Windows.MessageBox.Show(
                    "Video Screensaver\n\nVideo is embedded in this screensaver.\nNo configuration needed.",
                    "Video Screensaver Settings",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                break;

            case "p":
                break;

            default:
                RunScreensaver();
                break;
        }
    }

    private static void RunScreensaver()
    {
        var settings = LoadSettings();

        string videoPath;
        try
        {
            videoPath = ExtractVideoToTemp(reuseExisting: !settings.DeleteTempVideoOnExit);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error loading video: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var app = new System.Windows.Application();
        var players = new List<MediaPlayer>();

        void Exit()
        {
            players.ForEach(player => player.Close());
            if (settings.DeleteTempVideoOnExit)
            {
                try
                {
                    File.Delete(videoPath);
                }
                catch (IOException)
                {
                    // Still locked: the next run overwrites the same path, so copies don't pile up.
                }
            }
            Environment.Exit(0);
        }

        var windows = Screen.AllScreens.Select(screen => new ScreensaverWindow(screen, settings, Exit)).ToList();
        var videoWindows = settings.PrimaryMonitorOnly ? windows.Where(window => window.IsPrimary).ToList() : windows;

        if (settings.SharedPlayer)
        {
            players.Add(StartPlayer(videoPath, settings, videoWindows));
        }
        else
        {
            players.AddRange(videoWindows.Select(window => StartPlayer(videoPath, settings, [window])));
        }

        windows.ForEach(window => window.Show());
        app.Run();
    }

    // A player drawn by several windows plays its audio once and shows them all the same frame.
    private static MediaPlayer StartPlayer(string videoPath, ScreensaverSettings settings, List<ScreensaverWindow> windows)
    {
        var player = new MediaPlayer
        {
            IsMuted = settings.Muted,
            Volume = settings.Volume / 100.0
        };
        player.MediaOpened += (_, _) => windows.ForEach(window => window.ShowVideo(player));
        player.MediaEnded += (_, _) =>
        {
            player.Position = TimeSpan.Zero;
            player.Play();
        };
        player.Open(new Uri(videoPath));
        player.Play();
        return player;
    }

    private static ScreensaverSettings LoadSettings()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("VideoScreensaver.Resources.settings.json");
        if (stream == null)
        {
            return new ScreensaverSettings();
        }
        return JsonSerializer.Deserialize<ScreensaverSettings>(stream) ?? new ScreensaverSettings();
    }

    private static string ExtractVideoToTemp(bool reuseExisting)
    {
        // Stable per .scr (string.GetHashCode is randomized per process), so a leftover copy gets overwritten.
        var exePath = Environment.ProcessPath ?? "default";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(exePath)))[..8];
        var videoPath = Path.Combine(Path.GetTempPath(), $"videoscreensaver_{hash}.mp4");

        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "VideoScreensaver.Resources.video.mp4";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new Exception("Embedded video not found.");
        }

        // Size check: a copy cut short by a killed run is extracted again.
        if (reuseExisting && File.Exists(videoPath) && new FileInfo(videoPath).Length == stream.Length)
        {
            return videoPath;
        }

        using var fileStream = File.Create(videoPath);
        stream.CopyTo(fileStream);
        return videoPath;
    }
}
