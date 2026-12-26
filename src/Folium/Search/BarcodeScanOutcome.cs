namespace Folium.Search;

/// <summary>How a scan ended.</summary>
public enum BarcodeScanOutcome
{
    /// <summary>The person closed the scanner.</summary>
    Canceled = 0,

    /// <summary>The scanner read a barcode.</summary>
    Code = 1,

    /// <summary>The phone is still downloading the scanner.</summary>
    Downloading = 2,

    /// <summary>The scanner is not allowed to use the camera.</summary>
    NoCamera = 3,

    /// <summary>The scanner did not work.</summary>
    Failed = 4,
}
