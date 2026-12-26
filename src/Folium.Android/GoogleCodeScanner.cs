using Android.Content;
using Android.Gms.Common;
using Android.Gms.Common.ModuleInstall;
using Folium.Search;
using Xamarin.Google.MLKit.Common;
using Xamarin.Google.MLKit.Vision.Barcode.Common;
using Xamarin.Google.MLKit.Vision.CodeScanner;

namespace Folium.Android;

/// <summary>Scans with the Google code scanner. Google Play services owns the camera, so Folium needs no camera permission.</summary>
/// <param name="context">The Android app context.</param>
public sealed class GoogleCodeScanner(Context context) : IBarcodeScanner
{
    /// <inheritdoc />
    public bool IsAvailable => GoogleApiAvailability.Instance.IsGooglePlayServicesAvailable(context) == ConnectionResult.Success;

    /// <inheritdoc />
    public async Task<BarcodeScan> ScanAsync(CancellationToken cancellation)
    {
        try
        {
            using GmsBarcodeScannerOptions.Builder builder = new();
            using GmsBarcodeScannerOptions options = builder.SetBarcodeFormats(Barcode.FormatEan13).EnableAutoZoom().Build();
            IGmsBarcodeScanner scanner = GmsBarcodeScanning.GetClient(context, options);
            if (!await IsDownloadedAsync(scanner).ConfigureAwait(true))
            {
                return new BarcodeScan(BarcodeScanOutcome.Downloading);
            }

            // The person can leave the search while Google Play services looks for the scanner.
            cancellation.ThrowIfCancellationRequested();
            Barcode? barcode = await GoogleTask.WaitAsync<Barcode>(scanner.StartScan()).ConfigureAwait(true);
            return new BarcodeScan(BarcodeScanOutcome.Code, barcode?.RawValue ?? "");
        }
        catch (OperationCanceledException)
        {
            return new BarcodeScan(BarcodeScanOutcome.Canceled);
        }
        catch (Java.Lang.Exception exception)
        {
            _ = global::Android.Util.Log.Warn("Folium", exception, "The code scanner failed.");
            return new BarcodeScan(Outcome(exception));
        }
    }

    /// <summary>Asks for the download when the phone does not have the scanner. Only the Play Store downloads it with the app.</summary>
    /// <param name="scanner">The scanner to look for.</param>
    private async Task<bool> IsDownloadedAsync(IGmsBarcodeScanner scanner)
    {
        IModuleInstallClient modules = ModuleInstall.GetClient(context);
        ModuleAvailabilityResponse? found = await GoogleTask.WaitAsync<ModuleAvailabilityResponse>(modules.AreModulesAvailable(scanner)).ConfigureAwait(true);
        if (found?.AreModulesAvailable() == true)
        {
            return true;
        }

        using ModuleInstallRequest request = ModuleInstallRequest.NewBuilder().AddApi(scanner).Build();
        ModuleInstallResponse? started = await GoogleTask.WaitAsync<ModuleInstallResponse>(modules.InstallModules(request)).ConfigureAwait(true);
        return started?.AreModulesAlreadyInstalled() == true;
    }

    private static BarcodeScanOutcome Outcome(Java.Lang.Exception exception)
    {
        return (exception as MlKitException)?.ErrorCode switch
        {
            MlKitException.CodeScannerCancelled => BarcodeScanOutcome.Canceled,
            MlKitException.CodeScannerCameraPermissionNotGranted => BarcodeScanOutcome.NoCamera,
            MlKitException.CodeScannerUnavailable => BarcodeScanOutcome.Downloading,
            _ => BarcodeScanOutcome.Failed,
        };
    }
}
