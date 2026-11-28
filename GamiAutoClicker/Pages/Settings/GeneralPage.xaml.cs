using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Linq;
using Windows.System;

namespace GamiAutoClicker.Pages.Settings;

internal sealed partial class GeneralPage : Page {
	private const double restoreDefaultsBreakpoint = 470;
	private const double twoColumnsWidth = 590;

	internal GeneralViewModel ViewModel { get; } = new();

	public GeneralPage() {
		InitializeComponent();
	}

	private void OnLoaded(object sender, RoutedEventArgs e) {
		ViewModel.Refresh();
		UpdateLayout(RootGrid.ActualWidth);
	}

	private void OnSizeChanged(object sender, SizeChangedEventArgs e) => UpdateLayout(e.NewSize.Width);

	private void UpdateLayout(double width) {
		VisualStateManager.GoToState(this, width >= restoreDefaultsBreakpoint ? "RestoreExpanded" : "RestoreCollapsed", false);
		VisualStateManager.GoToState(this, width >= twoColumnsWidth ? "TwoColumns" : "SingleColumn", false);
	}
}

internal sealed partial class GeneralViewModel : ObservableObject {
	private bool hasError;
	private string errorMessage = string.Empty;

	public string[] KeyLabels { get; } = [.. GeneralSettings.Keys.Select(GeneralSettings.KeyLabel)];
	public string[] LanguageLabels { get; } = [.. Localization.Languages.Select(Localization.LanguageLabel)];

	public int ToggleKeyIndex {
		get => Array.IndexOf(GeneralSettings.Keys, GeneralSettings.ToggleKey);
		set {
			if ((uint)value >= GeneralSettings.Keys.Length) return;
			VirtualKey key = GeneralSettings.Keys[value];
			if (key == GeneralSettings.ToggleKey) return;
			Apply(key, GeneralSettings.HoldKey, GeneralSettings.Language);
		}
	}

	public int HoldKeyIndex {
		get => Array.IndexOf(GeneralSettings.Keys, GeneralSettings.HoldKey);
		set {
			if ((uint)value >= GeneralSettings.Keys.Length) return;
			VirtualKey key = GeneralSettings.Keys[value];
			if (key == GeneralSettings.HoldKey) return;
			Apply(GeneralSettings.ToggleKey, key, GeneralSettings.Language);
		}
	}

	public int LanguageIndex {
		get => Array.IndexOf(Localization.Languages, GeneralSettings.Language);
		set {
			if ((uint)value >= Localization.Languages.Length) return;
			string language = Localization.Languages[value];
			if (language == GeneralSettings.Language) return;
			Apply(GeneralSettings.ToggleKey, GeneralSettings.HoldKey, language);
		}
	}

	public bool HasError {
		get => hasError;
		set => SetProperty(ref hasError, value);
	}

	public string ErrorMessage {
		get => errorMessage;
		private set => SetProperty(ref errorMessage, value);
	}

	public void Refresh() => NotifyAllChanged();

	public void RestoreDefaults() => Apply(VirtualKey.F8, VirtualKey.XButton1, "system");

	private void Apply(VirtualKey toggle, VirtualKey hold, string language) {
		bool applied = GeneralSettings.TryApply(toggle, hold, language, out string error);
		ErrorMessage = error;
		HasError = !applied;
		OnPropertyChanged(nameof(ToggleKeyIndex));
		OnPropertyChanged(nameof(HoldKeyIndex));
		OnPropertyChanged(nameof(LanguageIndex));
	}
}
