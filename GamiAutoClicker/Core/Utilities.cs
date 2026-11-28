using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.UI;
using EasyWindows = Gami.EasyWindows;

namespace GamiAutoClicker;

internal static class Utilities {
	private const int CheckerSize = 4;
	private static readonly Dictionary<(int Width, int Height, Color Color), ImageBrush> CheckeredBrushCache = new();

	internal static readonly Color CheckerBackgroundColor = Color.FromArgb(0x19, 0x80, 0x80, 0x80);

	public static void OpenSettingsWindow(object _, RoutedEventArgs __) =>
		EasyWindows.CreateWindow(WindowKey.Settings);

	public static ImageBrush? GetCheckeredBrush(int width, int height, Color checkerColor) {
		if (width <= 0 || height <= 0) return null;

		var key = (width, height, checkerColor);
		if (CheckeredBrushCache.TryGetValue(key, out ImageBrush? cached)) return cached;

		byte[] pixels = CreateCheckeredPixels(width, height, checkerColor);
		var writableBitmap = new WriteableBitmap(width, height);
		using (Stream stream = writableBitmap.PixelBuffer.AsStream()) {
			stream.Write(pixels, 0, pixels.Length);
		}

		var brush = new ImageBrush {
			ImageSource = writableBitmap,
			Stretch = Stretch.None
		};
		CheckeredBrushCache[key] = brush;
		return brush;
	}

	private static byte[] CreateCheckeredPixels(int width, int height, Color checkerColor) {
		byte[] bgra = new byte[width * height * 4];
		byte b = (byte)(checkerColor.B * checkerColor.A / 255);
		byte g = (byte)(checkerColor.G * checkerColor.A / 255);
		byte r = (byte)(checkerColor.R * checkerColor.A / 255);
		byte a = checkerColor.A;

		int offset = 0;
		for (int y = 0; y < height; y++) {
			int yTile = y / CheckerSize;
			for (int x = 0; x < width; x++) {
				if (((x / CheckerSize) + yTile) % 2 != 0) {
					bgra[offset] = b;
					bgra[offset + 1] = g;
					bgra[offset + 2] = r;
					bgra[offset + 3] = a;
				}
				offset += 4;
			}
		}

		return bgra;
	}
}
