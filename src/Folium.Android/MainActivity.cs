using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.Views;
using AndroidX.Activity;
using Avalonia;
using Avalonia.Android;
using Avalonia.Controls;
using Avalonia.Styling;

namespace Folium.Android;

/// <summary>The Android activity that shows Folium.</summary>
[Activity(Label = "Folium", Theme = "@style/Theme.AppCompat.NoActionBar", MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.FontScale,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public class MainActivity : AvaloniaMainActivity
{
    private LibraryBackCallback? _libraryBackCallback;

    /// <summary>Registers the back callback after the activity starts.</summary>
    /// <param name="savedInstanceState">The state from a previous instance. Null when the activity starts fresh.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ApplySystemFontScale(Resources?.Configuration?.FontScale ?? 1);
        DrawBehindSystemBars();
        _libraryBackCallback = new LibraryBackCallback(this);
        OnBackPressedDispatcher.AddCallback(this, _libraryBackCallback);
        Avalonia.Application.Current?.ActualThemeVariantChanged += ThemeChanged;
    }

    /// <summary>Checks for a due app update when the activity resumes.</summary>
    protected override void OnResume()
    {
        base.OnResume();
        if (Avalonia.Application.Current is App { Library.Updates: { } updates })
        {
            updates.OnResume(UpdateInstallReceiver.ConsumeConfirmationPromptReturn());
            _ = updates.CheckAtStartAsync();
        }
    }

    /// <summary>Records when Android pauses Folium for the package install prompt.</summary>
    protected override void OnPause()
    {
        base.OnPause();
        UpdateInstallReceiver.MarkConfirmationPromptShown();
    }

    /// <summary>Applies the system text size after a handled configuration change.</summary>
    /// <param name="newConfig">The new Android configuration.</param>
    public override void OnConfigurationChanged(Configuration newConfig)
    {
        ArgumentNullException.ThrowIfNull(newConfig);
        base.OnConfigurationChanged(newConfig);
        ApplySystemFontScale(newConfig.FontScale);
        _ = Window?.DecorView.Post(RefreshNavigationButtons);
    }

    /// <summary>Releases the back callback before the activity stops.</summary>
    protected override void OnDestroy()
    {
        _libraryBackCallback?.Dispose();
        _libraryBackCallback = null;
        Avalonia.Application.Current?.ActualThemeVariantChanged -= ThemeChanged;
        base.OnDestroy();
    }

    /// <summary>Releases the back callback when the activity is disposed.</summary>
    /// <param name="disposing">True when managed resources are released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _libraryBackCallback?.Dispose();
            _libraryBackCallback = null;
        }

        base.Dispose(disposing);
    }

    private void ThemeChanged(object? sender, EventArgs e)
    {
        _ = Window?.DecorView.Post(RefreshNavigationButtons);
    }

    /// <summary>Lets the app fill the area behind the system bars. Android 15 always does this, older versions only on request.</summary>
    private void DrawBehindSystemBars()
    {
        if (Window is null || TopLevel.GetTopLevel(Content as Visual)?.InsetsManager is not { } insets)
        {
            return;
        }

        // Android can draw a gray veil behind the buttons of a transparent bar.
        Window.NavigationBarContrastEnforced = false;

        // Make this request only here. A later one adds the flags below again.
        insets.DisplayEdgeToEdgePreference = true;
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            // The request adds these two flags. With them, Android draws a dark veil over both bars and ignores their colors.
            Window.ClearFlags(WindowManagerFlags.TranslucentStatus | WindowManagerFlags.TranslucentNavigation);
            Window.AddFlags(WindowManagerFlags.DrawsSystemBarBackgrounds);
            Window.StatusBarContrastEnforced = false;
            Window.SetStatusBarColor(Color.Transparent);
            Window.SetNavigationBarColor(Color.Transparent);
        }
    }

    /// <summary>Makes the phone select the color of its navigation buttons again. After a change to dark, Samsung keeps the dark buttons and draws a light strip.</summary>
    private void RefreshNavigationButtons()
    {
        bool isDark = Avalonia.Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        Color color = isDark ? Color.Argb(0, 0, 0, 0) : Color.Argb(0, 255, 255, 255);
#pragma warning disable CA1422 // Android 15 shows no bar color, but this call is the only one that updates the buttons.
        Window?.SetNavigationBarColor(color);
#pragma warning restore CA1422
    }

    private static bool LeaveScreen()
    {
        return Avalonia.Application.Current is App { Library: { } library } && library.GoBack();
    }

    private static void ApplySystemFontScale(double scale)
    {
        if (Avalonia.Application.Current is App app)
        {
            app.ApplySystemFontScale(scale);
        }
    }

    private sealed class LibraryBackCallback(MainActivity activity) : OnBackPressedCallback(enabled: true)
    {
        public override void HandleOnBackPressed()
        {
            if (LeaveScreen())
            {
                return;
            }

            Enabled = false;
            activity.OnBackPressedDispatcher.OnBackPressed();
            Enabled = true;
        }
    }
}
