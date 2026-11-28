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

internal sealed partial class MainViewModel : ObservableObject, IDisposable {
	private static readonly VirtualKey[] mouseButtons = [
		VirtualKey.LeftButton, VirtualKey.RightButton, VirtualKey.MiddleButton,
		VirtualKey.XButton1, VirtualKey.XButton2
	];
	private readonly ClickEngine engine;
	private string? failureMessage;

	public string[] MouseButtonLabels { get; } = [.. Enumerable.Range(1, mouseButtons.Length).Select(button => Localization.Format("MouseTarget", button))];

	public string RandomOffsetName { get; } = Localization.Get("RandomOffset");
	public string RandomOffsetHint { get; } = Localization.Get("RandomOffsetHint");
	public string ClickTargetName { get; } = Localization.Get("Clicktarget");
	public string HoldModeName { get; } = Localization.Get("Holdmode");
	public string EnableClickingName { get; } = Localization.Get("Enableclicking");

	public MainViewModel(ClickEngine engine) {
		this.engine = engine;
		this.engine.ToggleRequested += OnToggleRequested;
		this.engine.ClickingFailed += OnClickingFailed;
		GeneralSettings.Changed += OnGeneralSettingsChanged;
	}

	public void Dispose() {
		engine.ToggleRequested -= OnToggleRequested;
		engine.ClickingFailed -= OnClickingFailed;
		GeneralSettings.Changed -= OnGeneralSettingsChanged;
	}

	public double DelayMilliseconds {
		get => engine.IntervalMilliseconds;
		set {
			if (!double.IsFinite(value)) return;
			double clamped = Math.Clamp(value, ClickEngine.MinimumIntervalMilliseconds, 1_000_000);
			if (clamped == engine.IntervalMilliseconds) return;
			engine.IntervalMilliseconds = clamped;
			OnPropertyChanged(nameof(ClicksPerSecond));
		}
	}

	public double ClicksPerSecond {
		get => 1000d / engine.IntervalMilliseconds;
		set {
			if (!double.IsFinite(value) || value <= 0) return;
			double clamped = Math.Clamp(value, 0.001, ClickEngine.MaximumClicksPerSecond);
			double interval = 1000d / clamped;
			if (interval == engine.IntervalMilliseconds) return;
			engine.IntervalMilliseconds = interval;
			OnPropertyChanged(nameof(DelayMilliseconds));
		}
	}

	public double RandomOffsetMilliseconds {
		get => engine.RandomOffsetMilliseconds;
		set {
			if (!double.IsFinite(value)) return;
			double clamped = Math.Clamp(value, 0, 1_000_000);
			if (clamped == engine.RandomOffsetMilliseconds) return;
			engine.RandomOffsetMilliseconds = clamped;
			OnPropertyChanged(nameof(RandomOffsetMilliseconds));
		}
	}

	public int SelectedMouseButtonIndex {
		get => Math.Max(0, Array.IndexOf(mouseButtons, engine.MouseButton));
		set {
			if ((uint)value >= mouseButtons.Length) return;
			VirtualKey button = mouseButtons[value];
			if (engine.MouseButton == button) return;
			engine.MouseButton = button;
			OnPropertyChanged(nameof(SelectedMouseButtonIndex));
		}
	}

	public bool HoldMode {
		get => engine.HoldMode;
		set {
			if (engine.HoldMode == value) return;
			engine.HoldMode = value;
			OnPropertyChanged(nameof(HoldMode));
		}
	}

	public bool ClickingEnabled {
		get => engine.Enabled;
		set {
			if (engine.Enabled == value && failureMessage is null) return;
			engine.Enabled = value;
			failureMessage = null;
			NotifyClickingStateChanged();
		}
	}

	public bool ControlsEnabled => !engine.Enabled;

	public string StatusText => failureMessage is not null
		? Localization.Get("Blocked")
		: Localization.Get(engine.Enabled ? "Enabled" : "Disabled");

	public string? StatusToolTip => failureMessage;

	public string ToggleHint => Localization.Format("ToggleHint", GeneralSettings.KeyLabel(engine.ToggleKey));
	public string HoldHint => Localization.Format("HoldHint", GeneralSettings.KeyLabel(engine.HoldKey));

	private void OnToggleRequested() => ClickingEnabled = !ClickingEnabled;

	private void OnClickingFailed(string message) {
		engine.Enabled = false;
		failureMessage = message;
		NotifyClickingStateChanged();
	}

	private void OnGeneralSettingsChanged() {
		engine.Enabled = false;
		engine.ToggleKey = GeneralSettings.ToggleKey;
		engine.HoldKey = GeneralSettings.HoldKey;
		failureMessage = null;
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
}
