using System.Windows;
using System.Windows.Input;
using System.Windows.Forms;
using System.Windows.Media;

namespace VideoScreensaver;

public partial class ScreensaverWindow : Window
{
    private readonly System.Drawing.Point _initialMousePosition;
    private readonly Screen _targetScreen;
    private readonly Action _exit;
    private readonly bool _exitOnAnyMonitor;

    public bool IsPrimary { get; }

    public ScreensaverWindow(Screen screen, ScreensaverSettings settings, Action exit)
    {
        InitializeComponent();

        _targetScreen = screen;
        _exit = exit;
        _exitOnAnyMonitor = settings.ExitOnAnyMonitor;
        _initialMousePosition = GetMousePosition();
        IsPrimary = screen.Primary;

        VideoImage.Stretch = settings.FitWholeVideo ? Stretch.Uniform : Stretch.UniformToFill;
        if (!settings.CenterVideo)
        {
            VideoImage.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
            VideoImage.VerticalAlignment = System.Windows.VerticalAlignment.Stretch;
        }

        this.Left = screen.Bounds.Left;
        this.Top = screen.Bounds.Top;
        this.Width = screen.Bounds.Width;
        this.Height = screen.Bounds.Height;
        this.WindowState = WindowState.Normal;

        this.KeyDown += Window_KeyDown;
        this.MouseMove += Window_MouseMove;
        this.MouseDown += Window_MouseDown;
    }

    public void ShowVideo(MediaPlayer player)
    {
        VideoImage.Source = new DrawingImage(new VideoDrawing
        {
            Player = player,
            Rect = new Rect(0, 0, player.NaturalVideoWidth, player.NaturalVideoHeight)
        });
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        ExitScreensaver();
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_exitOnAnyMonitor && !IsPrimary) return;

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
        _exit();
    }
}
