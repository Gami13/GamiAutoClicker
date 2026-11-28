using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Windows.UI;

namespace Gami;

public static partial class EasyWindows {
	[SuppressMessage("Design", "CA1515:Consider making public types internal", Justification = "Will be extracted to separate package")]
	public static ThemeSettings Theme { get; private set; } = ThemeSettings.Default;

	private static Dictionary<object, WindowController> WindowControllers { get; } = new();
	private static Dictionary<object, WindowOptionsBase> WindowConfigs { get; } = new();
	/// <summary>Read-only view of all registrations, including windows that are currently closed.</summary>
	public static IReadOnlyDictionary<object, WindowOptionsBase> Windows { get; } =
		new ReadOnlyDictionary<object, WindowOptionsBase>(WindowConfigs);
	private static BackdropValueSource BackdropValues { get; set; }

	private enum BackdropValueSource {
		Uninitialized,
		SystemDefaults,
		Custom
	}

	[SuppressMessage("Design", "CA1515:Consider making public types internal", Justification = "Will be extracted to separate package")]
	public static event EventHandler? ThemeChanged;

	public static void RegisterWindow(object key, WindowOptionsBase options) {
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(options);

		if (!WindowConfigs.TryAdd(key, options)) {
			throw new ArgumentException($"Window {key} is already registered.", nameof(key));
		}
	}

	internal static bool IsWindowOpen(object key) => WindowControllers.ContainsKey(key);

	private static bool _isReloading;

	/// <summary>
	/// Recreates content in every open window using its registered factory.
	/// Call on the windows' UI thread. Window identity and bounds are retained;
	/// content initializes its own state. Closed windows remain closed.
	/// </summary>
	public static void ReloadAllWindows() {
		if (_isReloading) throw new InvalidOperationException("Window reload is already in progress.");
		WindowController[] controllers = WindowControllers.Values.ToArray();
		foreach (WindowController controller in controllers) controller.ValidateReload();
		_isReloading = true;
		try {
			foreach (WindowController controller in controllers) controller.ReloadContent();
		}
		finally { _isReloading = false; }
	}

	internal static AppWindow GetAppWindow(object key) {
		Window? window = WindowControllers.TryGetValue(key, out WindowController? controller) ? controller.Window : null;
		if (window == null) throw new InvalidOperationException($"Window {key} not created.");
		return window.AppWindow;
	}

	internal static WindowOptionsBase GetWindowOptions(object key) {
		if (!WindowConfigs.TryGetValue(key, out WindowOptionsBase? options)) {
			throw new ArgumentException($"Window options {key} not registered.", nameof(key));
		}
		return options;
	}

	private static void ApplyToAllWindowControllers(Action<WindowController> action) {
		foreach (WindowController controller in WindowControllers.Values) action(controller);
	}

	private static void CaptureSystemBackdropDefaults(bool force = false) {
		if (BackdropValues != BackdropValueSource.Uninitialized && !force) return;

		foreach (WindowController window in WindowControllers.Values) {
			if (window.TryCaptureBackdropDefaults()) {
				BackdropValues = BackdropValueSource.SystemDefaults;
				break;
			}
		}
	}

	private static void NotifyThemeChanged() => ThemeChanged?.Invoke(null, EventArgs.Empty);

	public static void CreateWindow(object key) {
		if (!WindowConfigs.TryGetValue(key, out WindowOptionsBase? options)) {
			throw new ArgumentException($"Window options for {key} not found.");
		}
		if (WindowControllers.TryGetValue(key, out WindowController? controller)) {
			controller.Window.Activate();
			controller.Window.AppWindow.MoveInZOrderAtTop();
			return;
		}

		Window window = new();
		_ = WindowController.Register(window, key);
		CaptureSystemBackdropDefaults();

		window.Activate();
	}

	public static void ApplyTheme(ThemeSettings settings) {
		ArgumentNullException.ThrowIfNull(settings);
		if (!Enum.IsDefined(settings.BackdropMaterial)) {
			throw new ArgumentOutOfRangeException(nameof(settings), settings.BackdropMaterial, "Unsupported backdrop material.");
		}
		if (!Enum.IsDefined(settings.ColorMode)) {
			throw new ArgumentOutOfRangeException(nameof(settings), settings.ColorMode, "Unsupported color mode.");
		}

		ThemeSettings previous = Theme;
		if (settings == previous) return;

		bool customValuesChanged =
			settings.FallbackColor != previous.FallbackColor ||
			settings.TintColor != previous.TintColor ||
			settings.TintOpacity != previous.TintOpacity ||
			settings.LuminosityOpacity != previous.LuminosityOpacity;

		bool colorModeChanged = settings.ColorMode != previous.ColorMode;
		bool adapterChanged = settings.BackdropMaterial != previous.BackdropMaterial || settings.ShouldOverride != previous.ShouldOverride;

		if (customValuesChanged) {
			BackdropValues = BackdropValueSource.Custom;
		}
		else if (settings.ShouldOverride && !previous.ShouldOverride && BackdropValues != BackdropValueSource.Custom) {
			CaptureSystemBackdropDefaults(force: true);
			settings = Theme with {
				BackdropMaterial = settings.BackdropMaterial,
				ColorMode = settings.ColorMode,
				ShouldOverride = true
			};
		}

		Theme = settings;

		ApplyToAllWindowControllers(window => {
			if (colorModeChanged) window.SetTheme();
			if (adapterChanged) window.CreateAdapter();
			else if (customValuesChanged) window.Adapter?.ApplyOverrides(settings);
		});

		NotifyThemeChanged();
	}

	public static void UpdateTheme(Func<ThemeSettings, ThemeSettings> update) {
		ArgumentNullException.ThrowIfNull(update);
		ApplyTheme(update(Theme));
	}

	public static void SetOverrides(bool state) => UpdateTheme(t => t with { ShouldOverride = state });

	public static void SetBackdropMaterial(BackdropMaterial material) => UpdateTheme(t => t with { BackdropMaterial = material });

	public static void ApplyTheme(SystemBackdropTheme theme) => UpdateTheme(t => t with { ColorMode = theme });

	public static void SetFallbackColor(Color color) => UpdateTheme(t => t with { FallbackColor = color });

	public static void SetTintColor(Color color) => UpdateTheme(t => t with { TintColor = color });

	public static void SetTintOpacity(float opacity) => UpdateTheme(t => t with { TintOpacity = opacity });

	public static void SetLuminosityOpacity(float opacity) => UpdateTheme(t => t with { LuminosityOpacity = opacity });

	public static void RestoreThemeDefaults() {
		Theme = ThemeSettings.Default;
		BackdropValues = BackdropValueSource.Uninitialized;

		ApplyToAllWindowControllers(window => {
			window.SetTheme();
			window.CreateAdapter();
		});
		CaptureSystemBackdropDefaults(force: true);

		NotifyThemeChanged();
	}
}
