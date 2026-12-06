using System.Runtime.InteropServices;

namespace ETS2LA;

internal static class NativeMethods
{
	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	public static extern int MessageBox(nint hWnd, string text, string caption, uint type);
}
