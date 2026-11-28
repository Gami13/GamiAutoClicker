using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Diagnostics.CodeAnalysis;
using Windows.Graphics;
using Windows.UI;

namespace Gami;

public static partial class EasyWindows {

	public enum BackdropMaterial {
		Mica,
		MicaAlt,
		Acrylic,
		AcrylicThin
	}

	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Consumers intentionally use the cohesive EasyWindows.WindowTitle API.")]
	public readonly record struct WindowTitle {
		private readonly string? _staticTitle;
		private readonly Func<string>? _provider;

		public WindowTitle(string title) {
			ArgumentNullException.ThrowIfNull(title);
			_staticTitle = title;
		}

		public WindowTitle(Func<string> provider) {
			ArgumentNullException.ThrowIfNull(provider);
			_provider = provider;
		}

		public static WindowTitle FromString(string title) => new(title);
		public static WindowTitle Dynamic(Func<string> provider) => new(provider);

		public string Resolve() => _provider?.Invoke() ?? _staticTitle ?? string.Empty;

		public static implicit operator WindowTitle(string title) => new(title);
	}

	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Consumers intentionally use the cohesive EasyWindows.ButtonOptions API.")]
	public sealed class ButtonOptions {
		public required Symbol Icon { get; init; }
		public required Action Action { get; init; }
		public Func<string>? AccessibleNameProvider { get; init; }
	}

	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Consumers intentionally use the cohesive EasyWindows.ThemeSettings API.")]
	public sealed record ThemeSettings {
		public static ThemeSettings Default { get; } = new();

		public BackdropMaterial BackdropMaterial {
			get;
			init => field = Enum.IsDefined(value) ? value : field;
		} = BackdropMaterial.Acrylic;
		public SystemBackdropTheme ColorMode {
			get;
			init => field = Enum.IsDefined(value) ? value : field;
		} = SystemBackdropTheme.Default;


		public bool ShouldOverride { get; init; }

		public Color FallbackColor { get; init; } = Colors.White;
		public Color TintColor { get; init; } = Colors.White;

		public float TintOpacity {
			get;
			init => field = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;
		}

		public float LuminosityOpacity {
			get;
			init => field = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;
		}

		public ElementTheme ElementTheme => ColorMode switch {
			SystemBackdropTheme.Light => ElementTheme.Light,
			SystemBackdropTheme.Dark => ElementTheme.Dark,
			_ => ElementTheme.Default
		};

		internal bool HasSameBackdropValues(ThemeSettings other) =>
			FallbackColor == other.FallbackColor &&
			TintColor == other.TintColor &&
			TintOpacity == other.TintOpacity &&
			LuminosityOpacity == other.LuminosityOpacity;
	}

	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Consumers intentionally use the cohesive EasyWindows.WindowOptions API.")]
	public sealed class WindowOptions : WindowOptionsBase {
		/// <summary>Creates fresh content on opening and every reload. Disposable content is disposed on replacement or close.</summary>
		public required Func<UIElement> ContentFactory { get; init; }
		internal override UIElement CreateContent() => ContentFactory();
	}

	/// <summary>Retains the same state instance for the registration's lifetime, including closing and reopening.</summary>
	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Consumers intentionally use the cohesive EasyWindows.WindowOptions API.")]
	public sealed class WindowOptions<TState> : WindowOptionsBase where TState : class {
		/// <summary>Application-owned state. EasyWindows retains it without copying, serializing, or disposing it.</summary>
		[SuppressMessage("Naming", "CA1721", Justification = "State initializes typed options; GetState<T> retrieves it through a registration of unknown state type.")]
		public required TState State { get; init; }
		internal override object? RegisteredState => State;
		/// <summary>Creates fresh content using the retained state on opening and every reload.</summary>
		public required Func<TState, UIElement> ContentFactory { get; init; }
		internal override UIElement CreateContent() {
			ArgumentNullException.ThrowIfNull(State);
			return ContentFactory(State);
		}
	}

	/// <summary>Shared window configuration for factories with or without explicit state.</summary>
	[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Shared base for the cohesive EasyWindows.WindowOptions API.")]
	public abstract class WindowOptionsBase {
		private protected WindowOptionsBase() { }
		internal abstract UIElement CreateContent();
		internal virtual object? RegisteredState => null;

		/// <summary>Returns the retained state object by reference. Property changes are shared across content instances.</summary>
		/// <exception cref="InvalidOperationException">No state was registered, or it is incompatible with the requested type.</exception>
		public TState GetState<TState>() where TState : class {
			object state = RegisteredState
				?? throw new InvalidOperationException("This window registration has no state.");
			return state as TState
				?? throw new InvalidOperationException($"Window state is {state.GetType().FullName}, but {typeof(TState).FullName} was requested.");
		}

		public Action? Closed { get; init; }
		public required WindowTitle Title { get; init; }
		public required SizeInt32 DefaultSize { get; init; }
		public SizeInt32 MinimumSize { get; init; }
		public SizeInt32 MaximumSize { get; init; }
		public AppWindowPresenterKind PresenterKind { get; init; } = AppWindowPresenterKind.Default;
		public ButtonOptions? Button { get; init; }
		public bool IsResizable { get; init; } = true;
		public bool IsMinimizable { get; init; } = true;
		public bool IsMaximizable { get; init; } = true;
		public PointInt32? DefaultPosition { get; init; }
	}
}
