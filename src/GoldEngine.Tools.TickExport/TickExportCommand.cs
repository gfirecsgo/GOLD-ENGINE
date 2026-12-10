using GoldEngine.MT5;

namespace GoldEngine.Tools.TickExport;

public static class TickExportCommand
{
    public static Task<int> RunAsync(
        string[] args,
        Func<TickExportOptions, IReadOnlyMt5Adapter> adapterFactory,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken) => throw new NotImplementedException();
}
