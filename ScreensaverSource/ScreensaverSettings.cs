namespace VideoScreensaver;

// Compiled into both the Builder (writes Resources/settings.json) and the screensaver (reads it).
public class ScreensaverSettings
{
    public bool FitWholeVideo { get; set; }
    public bool PrimaryMonitorOnly { get; set; }
    public bool Muted { get; set; }
    public int Volume { get; set; } = 50;

    // Fixes over the original template. Off restores the original behavior, except
    // DeleteTempVideoOnExit: off keeps the extracted copy and reuses it next run.
    public bool CenterVideo { get; set; } = true;
    public bool SharedPlayer { get; set; } = true;
    public bool DeleteTempVideoOnExit { get; set; } = true;
    public bool ExitOnAnyMonitor { get; set; } = true;
}
