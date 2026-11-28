using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.ComponentModel;
using System.Linq;
using Windows.System;

namespace GamiAutoClicker.Pages.Settings;

internal sealed partial class GeneralPage : Page {
	private const double RestoreDefaultsBreakpoint = 470;
	private const double TwoColumnsWidth = 590;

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
		VisualStateManager.GoToState(this, width >= RestoreDefaultsBreakpoint ? "RestoreExpanded" : "RestoreCollapsed", false);
		VisualStateManager.GoToState(this, width >= TwoColumnsWidth ? "TwoColumns" : "SingleColumn", false);
	}
}

internal sealed class GeneralViewModel : INotifyPropertyChanged {
	private bool _hasError;
	private string _errorMessage = string.Empty;

	public event PropertyChangedEventHandler? PropertyChanged;

	public string[] KeyLabels { get; } = GeneralSettings.Keys.Select(GeneralSettings.KeyLabel).ToArray();
	public string[] LanguageLabels { get; } = Localization.Languages.Select(Localization.LanguageLabel).ToArray();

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
		get => _hasError;
		set {
			if (_hasError == value) return;
			_hasError = value;
			OnPropertyChanged(nameof(HasError));
		}
	}

	public string ErrorMessage {
		get => _errorMessage;
		private set {
			if (_errorMessage == value) return;
			_errorMessage = value;
			OnPropertyChanged(nameof(ErrorMessage));
		}
	}

	public void Refresh() => OnPropertyChanged(string.Empty);

	public void RestoreDefaults() => Apply(VirtualKey.F8, VirtualKey.XButton1, "system");

	private void Apply(VirtualKey toggle, VirtualKey hold, string language) {
		bool applied = GeneralSettings.TryApply(toggle, hold, language, out string error);
		ErrorMessage = error;
		HasError = !applied;
		OnPropertyChanged(nameof(ToggleKeyIndex));
		OnPropertyChanged(nameof(HoldKeyIndex));
		OnPropertyChanged(nameof(LanguageIndex));
	}

	private void OnPropertyChanged(string propertyName) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
