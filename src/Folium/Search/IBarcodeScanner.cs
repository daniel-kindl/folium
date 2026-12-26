namespace Folium.Search;

/// <summary>Reads one barcode with the camera of the phone.</summary>
public interface IBarcodeScanner
{
    /// <summary>True when this phone can scan.</summary>
    bool IsAvailable { get; }

    /// <summary>Opens the scanner and waits for a code, a cancel or a problem.</summary>
    Task<BarcodeScan> ScanAsync();
}
