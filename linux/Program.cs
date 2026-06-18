using System.Runtime.InteropServices;

namespace FileMover;

/// <summary>
/// Headless daemon entry point for Linux. Runs the shared <see cref="WatcherHost"/>
/// and stays alive until systemd (or Ctrl-C) sends SIGTERM/SIGINT, then shuts down
/// the watchers cleanly. Logs to stdout so `journalctl --user -u filemover` captures it.
/// </summary>
internal static class Program
{
    private static async Task Main(string[] args)
    {
        // Resolve the config path (creating it from the default template if missing)
        // and exit — used by install.sh so the file exists for review before first start.
        var configPath = ConfigLocator.Resolve();
        if (args.Contains("--print-config"))
        {
            Console.WriteLine(configPath);
            return;
        }

        Console.WriteLine($"FileMover daemon starting (config: {configPath})");

        using var host = new WatcherHost(configPath, Console.WriteLine);
        host.Start();

        var stop = new TaskCompletionSource();
        using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, _ => stop.TrySetResult());
        using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, ctx =>
        {
            ctx.Cancel = true;
            stop.TrySetResult();
        });

        await stop.Task;

        Console.WriteLine("FileMover daemon stopping.");
        host.Stop();
    }
}
