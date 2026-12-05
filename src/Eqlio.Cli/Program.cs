namespace Eqlio.Cli;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // Ctrl+C stops the scan (and a server scan on the server) instead of ending the process half-way.
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            if (!stop.IsCancellationRequested)
            {
                e.Cancel = true;
                stop.Cancel();
            }
        };

        return await CliApp.RunAsync(args, stop.Token);
    }
}
