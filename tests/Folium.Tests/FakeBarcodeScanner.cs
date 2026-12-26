using Folium.Search;

namespace Folium.Tests;

/// <summary>A scanner that gives a set answer and counts the scans.</summary>
internal sealed class FakeBarcodeScanner : IBarcodeScanner
{
    private CancellationToken _cancellation;

    public bool IsAvailable { get; set; } = true;

    public BarcodeScan Answer { get; set; } = new(BarcodeScanOutcome.Canceled);

    /// <summary>The failure of the next scan. Null gives the answer.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Holds the next scan until it is completed.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public int Scans { get; private set; }

    /// <summary>True when the last scan was told to keep the camera closed.</summary>
    public bool WasCanceled => _cancellation.IsCancellationRequested;

    public async Task<BarcodeScan> ScanAsync(CancellationToken cancellation)
    {
        _cancellation = cancellation;
        Scans++;
        await (Gate?.Task ?? Task.CompletedTask).ConfigureAwait(true);
        return Failure is null ? Answer : throw Failure;
    }
}
