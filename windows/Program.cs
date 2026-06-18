namespace FileMover;

/// <summary>
/// Main entry point for the FileMover tray application.
/// </summary>
static class Program
{
    /// <summary>
    /// Application entry method. Initializes and runs the tray application context.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}