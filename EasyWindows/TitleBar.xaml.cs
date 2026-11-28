using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using Windows.Foundation;
using Windows.Graphics;

namespace Gami;

internal sealed partial class TitleBar : UserControl {
	private readonly AppWindow appWindow;
	private readonly EasyWindows.WindowOptionsBase options;

	public TitleBar(AppWindow appWindow, EasyWindows.WindowOptionsBase options) {
		InitializeComponent();
		this.appWindow = appWindow;
		this.options = options;
		RefreshText();

		if (this.options.Button is { } button) {
			TitleBarButton.Visibility = Visibility.Visible;
			TitleBarButtonIcon.Symbol = button.Icon;
			TitleBarButton.Click += OnTitleBarButtonClick;
		}
	}

	internal void RefreshText() {
		TitleBarTextBlock.Text = options.Title.Resolve();
		if (options.Button?.AccessibleNameProvider is { } nameProvider) {
			string name = nameProvider();
			AutomationProperties.SetName(TitleBarButton, name);
			ToolTipService.SetToolTip(TitleBarButton, name);
		}
	}

	internal void SetActive(bool isActive) =>
		VisualStateManager.GoToState(this, isActive ? "Active" : "Inactive", false);

	private void OnTitleBarButtonClick(object sender, RoutedEventArgs e) =>
		options.Button?.Action();

	private void AppTitleBar_Loaded(object _, RoutedEventArgs __) => SetRegionsForCustomTitleBar();

	private void AppTitleBar_Unloaded(object _, RoutedEventArgs __) =>
		TitleBarButton.Click -= OnTitleBarButtonClick;

	private void AppTitleBar_SizeChanged(object _, SizeChangedEventArgs __) => SetRegionsForCustomTitleBar();

	private void SetRegionsForCustomTitleBar() {
		if (AppTitleBar.XamlRoot is not { } xamlRoot) return;

		double scaleAdjustment = xamlRoot.RasterizationScale;
		if (scaleAdjustment <= 0) return;

		RightPaddingColumn.Width = new GridLength(appWindow.TitleBar.RightInset / scaleAdjustment);
		LeftPaddingColumn.Width = new GridLength(appWindow.TitleBar.LeftInset / scaleAdjustment);

		if (options.Button is null) return;

		GeneralTransform transform = TitleBarButton.TransformToVisual(null);
		Rect bounds = transform.TransformBounds(new Rect(0, 0, TitleBarButton.ActualWidth, TitleBarButton.ActualHeight));
		RectInt32 buttonRect = GetRect(bounds, scaleAdjustment);

		InputNonClientPointerSource
			.GetForWindowId(appWindow.Id)
			.SetRegionRects(NonClientRegionKind.Passthrough, [buttonRect]);
	}

	private static RectInt32 GetRect(Rect bounds, double scale) => new(
		_X: (int)Math.Round(bounds.X * scale),
		_Y: (int)Math.Round(bounds.Y * scale),
		_Width: (int)Math.Round(bounds.Width * scale),
		_Height: (int)Math.Round(bounds.Height * scale)
	);
}
