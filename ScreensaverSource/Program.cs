using System.Windows;
using System.Windows.Forms;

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
                var app = new System.Windows.Application();
                var screens = Screen.AllScreens;

                if (screens.Length == 1)
                {
                    app.Run(new ScreensaverWindow());
                }
                else
                {
                    var windows = new List<ScreensaverWindow>();

                    for (int i = 0; i < screens.Length; i++)
                    {
                        bool isPrimary = screens[i].Primary;
                        var window = new ScreensaverWindow(screens[i], isPrimary);
                        windows.Add(window);
                    }

                    foreach (var window in windows)
                    {
                        window.Show();
                    }

                    app.Run();
                }
                break;
        }
    }
}
