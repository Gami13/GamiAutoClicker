using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.ComponentModel;
using System.Linq;
using Windows.System;

namespace GamiAutoClicker;

internal sealed partial class MainPage : Page, IDisposable {
	internal MainViewModel ViewModel { get; }

	public MainPage(ClickEngine engine) {
		ViewModel = new MainViewModel(engine);
		InitializeComponent();
		ViewModel.PropertyChanged += OnViewModelPropertyChanged;
	}

	public void Dispose() {
		ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
		Bindings.StopTracking();
		ViewModel.Dispose();
	}

	private void OnLoaded(object sender, RoutedEventArgs e) => UpdateClickingVisualState();

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e) {
		if (e.PropertyName is nameof(MainViewModel.ClickingEnabled) or "" or null) {
			UpdateClickingVisualState();
		}
	}

	private void UpdateClickingVisualState() =>
		VisualStateManager.GoToState(this, ViewModel.ClickingEnabled ? "ClickingEnabled" : "ClickingDisabled", false);
}

internal sealed class MainViewModel : INotifyPropertyChanged, IDisposable {
	private static readonly VirtualKey[] MouseButtons = [
		VirtualKey.LeftButton, VirtualKey.RightButton, VirtualKey.MiddleButton,
		VirtualKey.XButton1, VirtualKey.XButton2
	];
	private readonly ClickEngine _engine;
	private string? _failureMessage;

	public event PropertyChangedEventHandler? PropertyChanged;

	public string[] MouseButtonLabels { get; } = Enumerable.Range(1, MouseButtons.Length)
		.Select(button => Localization.Format("MouseTarget", button)).ToArray();

	public string RandomOffsetName { get; } = Localization.Get("RandomOffset");
	public string RandomOffsetHint { get; } = Localization.Get("RandomOffsetHint");
	public string ClickTargetName { get; } = Localization.Get("Clicktarget");
	public string HoldModeName { get; } = Localization.Get("Holdmode");
	public string EnableClickingName { get; } = Localization.Get("Enableclicking");

	public MainViewModel(ClickEngine engine) {
		_engine = engine;
		_engine.ToggleRequested += OnToggleRequested;
		_engine.ClickingFailed += OnClickingFailed;
		GeneralSettings.Changed += OnGeneralSettingsChanged;
	}

	public void Dispose() {
		_engine.ToggleRequested -= OnToggleRequested;
		_engine.ClickingFailed -= OnClickingFailed;
		GeneralSettings.Changed -= OnGeneralSettingsChanged;
	}

	public double DelayMilliseconds {
		get => _engine.IntervalMilliseconds;
		set {
			if (!double.IsFinite(value)) return;
			double clamped = Math.Clamp(value, ClickEngine.MinimumIntervalMilliseconds, 1_000_000);
			if (clamped == _engine.IntervalMilliseconds) return;
			_engine.IntervalMilliseconds = clamped;
			OnPropertyChanged(nameof(ClicksPerSecond));
		}
	}

	public double ClicksPerSecond {
		get => 1000d / _engine.IntervalMilliseconds;
		set {
			if (!double.IsFinite(value) || value <= 0) return;
			double clamped = Math.Clamp(value, 0.001, ClickEngine.MaximumClicksPerSecond);
			double interval = 1000d / clamped;
			if (interval == _engine.IntervalMilliseconds) return;
			_engine.IntervalMilliseconds = interval;
			OnPropertyChanged(nameof(DelayMilliseconds));
		}
	}

	public double RandomOffsetMilliseconds {
		get => _engine.RandomOffsetMilliseconds;
		set {
			if (!double.IsFinite(value)) return;
			double clamped = Math.Clamp(value, 0, 1_000_000);
			if (clamped == _engine.RandomOffsetMilliseconds) return;
			_engine.RandomOffsetMilliseconds = clamped;
			OnPropertyChanged(nameof(RandomOffsetMilliseconds));
		}
	}

	public int SelectedMouseButtonIndex {
		get => Math.Max(0, Array.IndexOf(MouseButtons, _engine.MouseButton));
		set {
			if ((uint)value >= MouseButtons.Length) return;
			VirtualKey button = MouseButtons[value];
			if (_engine.MouseButton == button) return;
			_engine.MouseButton = button;
			OnPropertyChanged(nameof(SelectedMouseButtonIndex));
		}
	}

	public bool HoldMode {
		get => _engine.HoldMode;
		set {
			if (_engine.HoldMode == value) return;
			_engine.HoldMode = value;
			OnPropertyChanged(nameof(HoldMode));
		}
	}

	public bool ClickingEnabled {
		get => _engine.Enabled;
		set {
			if (_engine.Enabled == value && _failureMessage is null) return;
			_engine.Enabled = value;
			_failureMessage = null;
			NotifyClickingStateChanged();
		}
	}

	public bool ControlsEnabled => !_engine.Enabled;

	public string StatusText => _failureMessage is not null
		? Localization.Get("Blocked")
		: Localization.Get(_engine.Enabled ? "Enabled" : "Disabled");

	public string? StatusToolTip => _failureMessage;

	public string ToggleHint => Localization.Format("ToggleHint", GeneralSettings.KeyLabel(_engine.ToggleKey));
	public string HoldHint => Localization.Format("HoldHint", GeneralSettings.KeyLabel(_engine.HoldKey));

	private void OnToggleRequested() => ClickingEnabled = !ClickingEnabled;

	private void OnClickingFailed(string message) {
		_engine.Enabled = false;
		_failureMessage = message;
		NotifyClickingStateChanged();
	}

	private void OnGeneralSettingsChanged() {
		_engine.Enabled = false;
		_engine.ToggleKey = GeneralSettings.ToggleKey;
		_engine.HoldKey = GeneralSettings.HoldKey;
		_failureMessage = null;
		NotifyClickingStateChanged();
		OnPropertyChanged(nameof(ToggleHint));
		OnPropertyChanged(nameof(HoldHint));
	}

	private void NotifyClickingStateChanged() {
		OnPropertyChanged(nameof(ClickingEnabled));
		OnPropertyChanged(nameof(ControlsEnabled));
		OnPropertyChanged(nameof(StatusText));
		OnPropertyChanged(nameof(StatusToolTip));
	}

	private void OnPropertyChanged(string propertyName) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
