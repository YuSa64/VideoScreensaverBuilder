using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Forms;

namespace VideoScreensaver;

public partial class ScreensaverWindow : Window
{
    private System.Drawing.Point _initialMousePosition;
    private bool _isInitialized = false;
    private readonly string _tempVideoPath;
    private readonly Screen _targetScreen;
    private readonly bool _isPrimary;

    public ScreensaverWindow() : this(Screen.PrimaryScreen!, true)
    {
    }

    public ScreensaverWindow(Screen screen, bool isPrimary)
    {
        InitializeComponent();

        _targetScreen = screen;
        _isPrimary = isPrimary;

        var exePath = Environment.ProcessPath ?? "default";
        var hash = exePath.GetHashCode().ToString("X8");
        _tempVideoPath = Path.Combine(Path.GetTempPath(), $"videoscreensaver_{hash}.mp4");

        this.Left = screen.Bounds.Left;
        this.Top = screen.Bounds.Top;
        this.Width = screen.Bounds.Width;
        this.Height = screen.Bounds.Height;
        this.WindowState = WindowState.Normal;

        this.Loaded += Window_Loaded;
        this.KeyDown += Window_KeyDown;
        this.MouseMove += Window_MouseMove;
        this.MouseDown += Window_MouseDown;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            ExtractVideoToTemp();
            VideoPlayer.Source = new Uri(_tempVideoPath);
            VideoPlayer.Play();

            if (_isPrimary)
            {
                _initialMousePosition = GetMousePosition();
                _isInitialized = true;
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error loading video: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void ExtractVideoToTemp()
    {
        if (File.Exists(_tempVideoPath))
        {
            var fileInfo = new FileInfo(_tempVideoPath);
            if (fileInfo.Length > 0)
                return;
        }

        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "VideoScreensaver.Resources.video.mp4";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new Exception("Embedded video not found.");
        }

        using var fileStream = File.Create(_tempVideoPath);
        stream.CopyTo(fileStream);
    }

    private void VideoPlayer_MediaEnded(object sender, RoutedEventArgs e)
    {
        VideoPlayer.Position = TimeSpan.Zero;
        VideoPlayer.Play();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        ExitScreensaver();
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isInitialized || !_isPrimary) return;

        var currentPos = GetMousePosition();

        if (Math.Abs(currentPos.X - _initialMousePosition.X) > 15 ||
            Math.Abs(currentPos.Y - _initialMousePosition.Y) > 15)
        {
            ExitScreensaver();
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        ExitScreensaver();
    }

    private System.Drawing.Point GetMousePosition()
    {
        return System.Windows.Forms.Cursor.Position;
    }

    private void ExitScreensaver()
    {
        Environment.Exit(0);
    }

    protected override void OnClosed(EventArgs e)
    {
        try
        {
            VideoPlayer.Stop();
            VideoPlayer.Source = null;

            if (_isPrimary && File.Exists(_tempVideoPath))
            {
                File.Delete(_tempVideoPath);
            }
        }
        catch { }

        base.OnClosed(e);
    }
}
