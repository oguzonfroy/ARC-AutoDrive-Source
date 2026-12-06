using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ETS2LA.Overlay;

public static class NativeMethods
{
	public struct POINT
	{
		public int X;

		public int Y;
	}

	private const int GWL_EXSTYLE = -20;

	private const long WS_EX_TOOLWINDOW = 128L;

	private const long WS_EX_APPWINDOW = 262144L;

	private const long WS_EX_NOACTIVATE = 134217728L;

	private const long WS_EX_LAYERED = 524288L;

	private const uint LWA_COLORKEY = 1u;

	[DllImport("winmm.dll", EntryPoint = "timeBeginPeriod", SetLastError = true)]
	public static extern uint TimeBeginPeriod(uint uMilliseconds);

	[DllImport("winmm.dll", EntryPoint = "timeEndPeriod", SetLastError = true)]
	public static extern uint TimeEndPeriod(uint uMilliseconds);

	[DllImport("user32.dll")]
	public static extern bool GetCursorPos(out POINT point);

	[DllImport("user32.dll")]
	public static extern nint GetForegroundWindow();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowTextW(nint hWnd, StringBuilder text, int maxCount);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindowW(string? className, string windowName);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
	private static extern nint GetWindowLongPtr(nint hWnd, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
	private static extern nint SetWindowLongPtr(nint hWnd, int index, nint value);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(nint hWnd, uint colorKey, byte alpha, uint flags);

	public static void KeepOutOfTaskSwitcher(string title)
	{
		nint num = FindWindowW(null, title);
		if (num != IntPtr.Zero)
		{
			long num2 = ((IntPtr)GetWindowLongPtr(num, -20)).ToInt64();
			num2 = (num2 | 0x80 | 0x8000000 | 0x80000) & -262145;
			SetWindowLongPtr(num, -20, new IntPtr(num2));
			SetLayeredWindowAttributes(num, 0u, 0, 1u);
		}
	}
}
