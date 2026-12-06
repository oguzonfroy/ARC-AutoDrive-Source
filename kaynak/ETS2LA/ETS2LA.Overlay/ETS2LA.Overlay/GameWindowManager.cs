using System;
using System.Runtime.InteropServices;

namespace ETS2LA.Overlay;

public static class GameWindowManager
{
	public struct WindowRect
	{
		public int X;

		public int Y;

		public int Width;

		public int Height;
	}

	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	private struct POINT
	{
		public int X;

		public int Y;
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern nint FindWindow(string lpClassName, string lpWindowName);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(nint hWnd, out RECT lpRect);

	[DllImport("user32.dll")]
	private static extern bool ClientToScreen(nint hWnd, ref POINT lpPoint);

	public static WindowRect GetGameWindowRect()
	{
		nint num = FindWindow(null, "Euro Truck Simulator 2");
		if (num == IntPtr.Zero)
		{
			return new WindowRect
			{
				X = 0,
				Y = 0,
				Width = 1,
				Height = 1
			};
		}
		GetClientRect(num, out var lpRect);
		POINT lpPoint = new POINT
		{
			X = lpRect.Left,
			Y = lpRect.Top
		};
		ClientToScreen(num, ref lpPoint);
		return new WindowRect
		{
			X = lpPoint.X,
			Y = lpPoint.Y,
			Width = lpRect.Right - lpRect.Left,
			Height = lpRect.Bottom - lpRect.Top
		};
	}
}
