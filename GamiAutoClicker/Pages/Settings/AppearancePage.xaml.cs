using Gami;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Windows.UI;

namespace GamiAutoClicker.Pages.Settings;

internal sealed partial class AppearancePage : Page {
	private const double restoreDefaultsBreakpoint = 470;
	private const double twoSettingsColumnsWidth = 590;
	private const double twoColorPickersWidth = 820;

	internal AppearanceViewModel ViewModel { get; } = new();

	public AppearancePage() {
		InitializeComponent();
	}

	private void OnRootGridLoaded(object sender, RoutedEventArgs e) => UpdateResponsiveLayout(RootGrid.ActualWidth);

	private void OnRootGridSizeChanged(object sender, SizeChangedEventArgs e) => UpdateResponsiveLayout(e.NewSize.Width);

	private void UpdateResponsiveLayout(double width) {
		VisualStateManager.GoToState(this, width >= restoreDefaultsBreakpoint ? "RestoreExpanded" : "RestoreCollapsed", false);
		VisualStateManager.GoToState(this, width >= twoSettingsColumnsWidth ? "TwoColumns" : "SingleColumn", false);
		VisualStateManager.GoToState(this, width >= twoColorPickersWidth ? "SideBySideColorPickers" : "StackedColorPickers", false);
	}
}

[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Instance properties are required for INotifyPropertyChanged {x:Bind} notifications.")]
internal sealed partial class AppearanceViewModel : ObservableObject {
	private static readonly EasyWindows.BackdropMaterial[] materials = Enum.GetValues<EasyWindows.BackdropMaterial>();
	private static readonly SystemBackdropTheme[] themes = [
		SystemBackdropTheme.Dark, SystemBackdropTheme.Light, SystemBackdropTheme.Default
	];

	public string[] MaterialLabels { get; } = [.. materials.Select(FormatBackdropMaterial)];
	public string[] ThemeLabels { get; } = [.. themes.Select(value => Localization.Get(value.ToString()))];

	public int SelectedMaterialIndex {
		get => Math.Max(0, Array.IndexOf(materials, EasyWindows.Theme.BackdropMaterial));
		set {
			if ((uint)value >= materials.Length) return;
			EasyWindows.BackdropMaterial material = materials[value];
			if (EasyWindows.Theme.BackdropMaterial == material) return;
			EasyWindows.SetBackdropMaterial(material);
			OnPropertyChanged(nameof(SelectedMaterialIndex));
			OnPropertyChanged(nameof(PreviewMaterialText));
		}
	}

	public int SelectedThemeIndex {
		get => Math.Max(0, Array.IndexOf(themes, EasyWindows.Theme.ColorMode));
		set {
			if ((uint)value >= themes.Length) return;
			SystemBackdropTheme theme = themes[value];
			if (EasyWindows.Theme.ColorMode == theme) return;
			EasyWindows.ApplyTheme(theme);
			OnPropertyChanged(nameof(SelectedThemeIndex));
			OnPropertyChanged(nameof(PreviewThemeText));
		}
	}

	public bool ShouldOverride {
		get => EasyWindows.Theme.ShouldOverride;
		set {
			if (EasyWindows.Theme.ShouldOverride == value) return;
			EasyWindows.SetOverrides(value);
			NotifyAllChanged();
		}
	}

	public double AdvancedOpacity => EasyWindows.Theme.ShouldOverride ? 1.0 : 0.55;

	public Color FallbackColor {
		get => EasyWindows.Theme.FallbackColor;
		set {
			if (EasyWindows.Theme.FallbackColor == value) return;
			EasyWindows.SetFallbackColor(value);
			OnPropertyChanged(nameof(FallbackColor));
		}
	}

	public Color TintColor {
		get => EasyWindows.Theme.TintColor;
		set {
			if (EasyWindows.Theme.TintColor == value) return;
			EasyWindows.SetTintColor(value);
			OnPropertyChanged(nameof(TintColor));
		}
	}

	public double TintOpacity {
		get => EasyWindows.Theme.TintOpacity;
		set {
			EasyWindows.SetTintOpacity((float)value);
			OnPropertyChanged(nameof(TintOpacity));
		}
	}

	public double LuminosityOpacity {
		get => EasyWindows.Theme.LuminosityOpacity;
		set {
			EasyWindows.SetLuminosityOpacity((float)value);
			OnPropertyChanged(nameof(LuminosityOpacity));
		}
	}

	public string PreviewMaterialText => FormatBackdropMaterial(EasyWindows.Theme.BackdropMaterial);

	public string PreviewThemeText => EasyWindows.Theme.ColorMode switch {
		SystemBackdropTheme.Default => Localization.Get("FollowsWindowscolormode"),
		_ => Localization.Format("ColorModeSummary", Localization.Get(EasyWindows.Theme.ColorMode.ToString()))
	};

	public string PreviewOverrideText => EasyWindows.Theme.ShouldOverride
		? Localization.Get("Customcolortuningisactive")
		: Localization.Get("Usingsystemmaterialdefaults");

	public void RestoreDefaults() {
		EasyWindows.RestoreThemeDefaults();
		NotifyAllChanged();
	}

	private static string FormatBackdropMaterial(EasyWindows.BackdropMaterial material) => material switch {
		EasyWindows.BackdropMaterial.MicaAlt => Localization.Get("MicaAlt"),
		EasyWindows.BackdropMaterial.AcrylicThin => Localization.Get("ThinAcrylic"),
		_ => Localization.Get(material.ToString())
	};
}
