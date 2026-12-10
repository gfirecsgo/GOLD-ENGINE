using GoldEngine.MT5;
using GoldEngine.Tools.TickExport;

const int ExitOk = 0;
const int ExitFailure = 1;
const int ExitUsage = 2;
const int ExitNoTicks = 3;

if (!TickExportArguments.TryParse(args, out var options, out var error))
{
    Console.Error.WriteLine(error);
    Console.Error.WriteLine(TickExportArguments.Usage);
    return ExitUsage;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    var transport = new Mt5PythonProcessTransport(new Mt5PythonTransportOptions(
        options!.PythonExecutable,
        options.WorkerScriptPath,
        options.TerminalPath,
        TickChunkMinutes: options.TickChunkMinutes));

    await using var adapter = new Mt5ReadOnlyAdapter(transport);
    await adapter.ConnectAsync(cancellation.Token);

    var summary = await TickExporter.ExportToFileAsync(
        adapter,
        new TickExportRequest(options.Symbol, options.FromUtc, options.ToUtc),
        options.OutputPath,
        options.Overwrite,
        cancellation.Token);

    Console.WriteLine(summary.Describe(options.Symbol));
    if (summary.Count == 0)
    {
        Console.Error.WriteLine("The terminal returned no ticks for this range; no file was written.");
        return ExitNoTicks;
    }

    Console.WriteLine($"Saved {Path.GetFullPath(options.OutputPath)}");
    return ExitOk;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelled; no file was written.");
    return ExitFailure;
}
catch (Exception exception) when (exception is IOException or InvalidDataException or InvalidOperationException
    or ArgumentException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
{
    Console.Error.WriteLine($"Tick export failed: {exception.Message}");
    return ExitFailure;
}
