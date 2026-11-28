using Gami;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Windows.UI;

namespace GamiAutoClicker.Pages.Settings;

internal sealed partial class AppearancePage : Page {
	private const double RestoreDefaultsBreakpoint = 470;
	private const double TwoSettingsColumnsWidth = 590;
	private const double TwoColorPickersWidth = 820;

	internal AppearanceViewModel ViewModel { get; } = new();

	public AppearancePage() {
		InitializeComponent();
	}

	private void OnRootGridLoaded(object sender, RoutedEventArgs e) => UpdateResponsiveLayout(RootGrid.ActualWidth);

	private void OnRootGridSizeChanged(object sender, SizeChangedEventArgs e) => UpdateResponsiveLayout(e.NewSize.Width);

	private void UpdateResponsiveLayout(double width) {
		VisualStateManager.GoToState(this, width >= RestoreDefaultsBreakpoint ? "RestoreExpanded" : "RestoreCollapsed", false);
		VisualStateManager.GoToState(this, width >= TwoSettingsColumnsWidth ? "TwoColumns" : "SingleColumn", false);
		VisualStateManager.GoToState(this, width >= TwoColorPickersWidth ? "SideBySideColorPickers" : "StackedColorPickers", false);
	}
}

[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Instance properties are required for INotifyPropertyChanged {x:Bind} notifications.")]
internal sealed class AppearanceViewModel : INotifyPropertyChanged {
	private static readonly EasyWindows.BackdropMaterial[] Materials = Enum.GetValues<EasyWindows.BackdropMaterial>();
	private static readonly SystemBackdropTheme[] Themes = [
		SystemBackdropTheme.Dark, SystemBackdropTheme.Light, SystemBackdropTheme.Default
	];

	public event PropertyChangedEventHandler? PropertyChanged;

	public string[] MaterialLabels { get; } = Materials.Select(FormatBackdropMaterial).ToArray();
	public string[] ThemeLabels { get; } = Themes.Select(value => Localization.Get(value.ToString())).ToArray();

	public int SelectedMaterialIndex {
		get => Math.Max(0, Array.IndexOf(Materials, EasyWindows.Theme.BackdropMaterial));
		set {
			if ((uint)value >= Materials.Length) return;
			EasyWindows.BackdropMaterial material = Materials[value];
			if (EasyWindows.Theme.BackdropMaterial == material) return;
			EasyWindows.SetBackdropMaterial(material);
			OnPropertyChanged(nameof(SelectedMaterialIndex));
			OnPropertyChanged(nameof(PreviewMaterialText));
		}
	}

	public int SelectedThemeIndex {
		get => Math.Max(0, Array.IndexOf(Themes, EasyWindows.Theme.Theme));
		set {
			if ((uint)value >= Themes.Length) return;
			SystemBackdropTheme theme = Themes[value];
			if (EasyWindows.Theme.Theme == theme) return;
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
			float clamped = (float)Math.Clamp(value, 0d, 1d);
			if (EasyWindows.Theme.TintOpacity == clamped) return;
			EasyWindows.SetTintOpacity(clamped);
			OnPropertyChanged(nameof(TintOpacity));
		}
	}

	public double LuminosityOpacity {
		get => EasyWindows.Theme.LuminosityOpacity;
		set {
			float clamped = (float)Math.Clamp(value, 0d, 1d);
			if (EasyWindows.Theme.LuminosityOpacity == clamped) return;
			EasyWindows.SetLuminosityOpacity(clamped);
			OnPropertyChanged(nameof(LuminosityOpacity));
		}
	}

	public string PreviewMaterialText => FormatBackdropMaterial(EasyWindows.Theme.BackdropMaterial);

	public string PreviewThemeText => EasyWindows.Theme.Theme switch {
		SystemBackdropTheme.Default => Localization.Get("FollowsWindowscolormode"),
		_ => Localization.Format("ColorModeSummary", Localization.Get(EasyWindows.Theme.Theme.ToString()))
	};

	public string PreviewOverrideText => EasyWindows.Theme.ShouldOverride
		? Localization.Get("Customcolortuningisactive")
		: Localization.Get("Usingsystemmaterialdefaults");

	public void RestoreDefaults() {
		EasyWindows.RestoreThemeDefaults();
		NotifyAllChanged();
	}

	private void NotifyAllChanged() => OnPropertyChanged(string.Empty);

	private void OnPropertyChanged(string propertyName) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

	private static string FormatBackdropMaterial(EasyWindows.BackdropMaterial material) => material switch {
		EasyWindows.BackdropMaterial.MicaAlt => Localization.Get("MicaAlt"),
		EasyWindows.BackdropMaterial.AcrylicThin => Localization.Get("ThinAcrylic"),
		_ => Localization.Get(material.ToString())
	};
}
