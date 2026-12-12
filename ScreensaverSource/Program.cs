using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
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
        string videoPath;
        try
        {
            videoPath = ExtractVideoToTemp();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error loading video: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var app = new System.Windows.Application();

        // One player for every screen: audio plays once and all monitors show the same frame.
        var player = new MediaPlayer();

        void Exit()
        {
            player.Close();
            try
            {
                File.Delete(videoPath);
            }
            catch (IOException)
            {
                // Still locked: the next run overwrites the same path, so copies don't pile up.
            }
            Environment.Exit(0);
        }

        var windows = Screen.AllScreens.Select(screen => new ScreensaverWindow(screen, Exit)).ToList();

        player.MediaOpened += (_, _) => windows.ForEach(window => window.ShowVideo(player));
        player.MediaEnded += (_, _) =>
        {
            player.Position = TimeSpan.Zero;
            player.Play();
        };
        player.Open(new Uri(videoPath));
        player.Play();

        windows.ForEach(window => window.Show());
        app.Run();
    }

    private static string ExtractVideoToTemp()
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

        using var fileStream = File.Create(videoPath);
        stream.CopyTo(fileStream);
        return videoPath;
    }
}
