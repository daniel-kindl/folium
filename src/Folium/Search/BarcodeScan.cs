namespace Folium.Search;

/// <summary>The answer of the scanner.</summary>
/// <param name="Outcome">How the scan ended.</param>
/// <param name="Code">The digits of the barcode. Empty without one.</param>
public sealed record BarcodeScan(BarcodeScanOutcome Outcome, string Code = "");
