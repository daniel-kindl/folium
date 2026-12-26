namespace Folium.Search;

/// <summary>Reads one barcode with the camera of the phone.</summary>
public interface IBarcodeScanner
{
    /// <summary>True when this phone can scan.</summary>
    bool IsAvailable { get; }

    /// <summary>Opens the scanner and waits for a code, a cancel or a problem.</summary>
    /// <param name="cancellation">Keeps the scanner closed when it is not open yet.</param>
    Task<BarcodeScan> ScanAsync(CancellationToken cancellation);
}
