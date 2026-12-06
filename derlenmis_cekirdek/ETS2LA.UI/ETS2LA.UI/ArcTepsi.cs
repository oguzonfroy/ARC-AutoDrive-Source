using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using ETS2LA.Backend.Events;
using Photino.NET;

namespace ETS2LA.UI;

internal static class ArcTepsi
{
	private delegate nint WndProc(nint hWnd, uint msg, nint wParam, nint lParam);

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct NOTIFYICONDATA
	{
		public int cbSize;

		public nint hWnd;

		public uint uID;

		public uint uFlags;

		public int uCallbackMessage;

		public nint hIcon;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string szTip;

		public uint dwState;

		public uint dwStateMask;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string szInfo;

		public uint uVersion;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
		public string szInfoTitle;

		public uint dwInfoFlags;

		public Guid guidItem;

		public nint hBalloonIcon;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WNDCLASSEX
	{
		public int cbSize;

		public uint style;

		public nint lpfnWndProc;

		public int cbClsExtra;

		public int cbWndExtra;

		public nint hInstance;

		public nint hIcon;

		public nint hCursor;

		public nint hbrBackground;

		public string? lpszMenuName;

		public string lpszClassName;

		public nint hIconSm;
	}

	private struct MSG
	{
		public nint hwnd;

		public uint message;

		public nint wParam;

		public nint lParam;

		public uint time;

		public int ptX;

		public int ptY;
	}

	private const int WM_USER = 1024;

	private const int CAGRI = 1101;

	private const int WM_LBUTTONUP = 514;

	private const int WM_LBUTTONDBLCLK = 515;

	private const int WM_RBUTTONUP = 517;

	private const int NIN_SELECT = 1024;

	private const int NIN_KEYSELECT = 1025;

	private const uint NIM_ADD = 0u;

	private const uint NIM_DELETE = 2u;

	private const uint NIF_MESSAGE = 1u;

	private const uint NIF_ICON = 2u;

	private const uint NIF_TIP = 4u;

	private const int SW_HIDE = 0;

	private const int SW_RESTORE = 9;

	private static PhotinoWindow? pencere;

	private static nint ikon;

	private static nint mesajPenceresi;

	private static int tepside;

	private static uint gorevCubuguYenilendi;

	private static WndProc? islemci;

	private static readonly ManualResetEventSlim hazir = new ManualResetEventSlim(initialState: false);

	internal static bool Tepside => Volatile.Read(in tepside) == 1;

	public static void Bagla(PhotinoWindow w, string ikonDosyasi)
	{
		pencere = w;
		try
		{
			ikon = LoadImage(IntPtr.Zero, Path.GetFullPath(ikonDosyasi), 1u, 0, 0, 80u);
		}
		catch
		{
			ikon = IntPtr.Zero;
		}
		Thread thread = new Thread(Dongu)
		{
			IsBackground = true,
			Name = "ARC tepsi"
		};
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		w.RegisterMinimizedHandler((object? s, EventArgs e) =>
		{
			TepsiyeIn();
			Yayinla(kucuk: true);
		});
		w.RegisterRestoredHandler((object? s, EventArgs e) =>
		{
			SimgeyiKaldir();
			Yayinla(kucuk: false);
		});
		w.RegisterMaximizedHandler((object? s, EventArgs e) =>
		{
			SimgeyiKaldir();
			Yayinla(kucuk: false);
		});
		AppDomain.CurrentDomain.ProcessExit += (object? s, EventArgs e) =>
		{
			SimgeyiKaldir();
		};
	}

	private static void TepsiyeIn()
	{
		PhotinoWindow photinoWindow = pencere;
		if (photinoWindow != null && hazir.Wait(2000) && mesajPenceresi != IntPtr.Zero && Interlocked.Exchange(ref tepside, 1) != 1)
		{
			if (!SimgeEkle())
			{
				Interlocked.Exchange(ref tepside, 0);
			}
			else
			{
				ShowWindow(photinoWindow.WindowHandle, 0);
			}
		}
	}

	private static bool SimgeEkle()
	{
		NOTIFYICONDATA lpData = Veri();
		lpData.uFlags = 7u;
		lpData.uCallbackMessage = 1101;
		lpData.hIcon = ikon;
		lpData.szTip = "ARC ETS2 Auto Drive";
		return Shell_NotifyIcon(0u, ref lpData);
	}

	private static void Yayinla(bool kucuk)
	{
		try
		{
			Events.Current.Publish("ARC.UI.Minimized", kucuk);
		}
		catch
		{
		}
	}

	private static void Ac()
	{
		PhotinoWindow w = pencere;
		if (w != null && Volatile.Read(in tepside) != 0)
		{
			SimgeyiKaldir();
			Yayinla(kucuk: false);
			w.Invoke(() =>
			{
				ShowWindow(w.WindowHandle, 9);
				SetForegroundWindow(w.WindowHandle);
			});
		}
	}

	private static void SimgeyiKaldir()
	{
		if (Interlocked.Exchange(ref tepside, 0) != 0)
		{
			NOTIFYICONDATA lpData = Veri();
			Shell_NotifyIcon(2u, ref lpData);
		}
	}

	private static NOTIFYICONDATA Veri()
	{
		return new NOTIFYICONDATA
		{
			cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
			hWnd = mesajPenceresi,
			uID = 1u,
			szTip = "",
			szInfo = "",
			szInfoTitle = ""
		};
	}

	private static void Dongu()
	{
		try
		{
			islemci = Islem;
			WNDCLASSEX lpwcx = new WNDCLASSEX
			{
				cbSize = Marshal.SizeOf<WNDCLASSEX>(),
				lpfnWndProc = Marshal.GetFunctionPointerForDelegate(islemci),
				hInstance = GetModuleHandle(null),
				lpszClassName = "ARCAutoDriveTepsi"
			};
			RegisterClassEx(ref lpwcx);
			gorevCubuguYenilendi = RegisterWindowMessage("TaskbarCreated");
			mesajPenceresi = CreateWindowEx(0, "ARCAutoDriveTepsi", "", int.MinValue, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, lpwcx.hInstance, IntPtr.Zero);
			if (mesajPenceresi != IntPtr.Zero)
			{
				ChangeWindowMessageFilterEx(mesajPenceresi, gorevCubuguYenilendi, 1u, IntPtr.Zero);
			}
		}
		finally
		{
			hazir.Set();
		}
		if (mesajPenceresi != IntPtr.Zero)
		{
			MSG msg;
			while (GetMessage(out msg, IntPtr.Zero, 0u, 0u) > 0)
			{
				TranslateMessage(ref msg);
				DispatchMessage(ref msg);
			}
		}
	}

	private static nint Islem(nint hWnd, uint msg, nint wParam, nint lParam)
	{
		if (msg == 1101)
		{
			int num = (int)(((IntPtr)lParam).ToInt64() & 0xFFFF);
			if (num == 514 || num == 515 || num == 517 || num == 1024 || num == 1025)
			{
				Ac();
			}
			return IntPtr.Zero;
		}
		if (msg == gorevCubuguYenilendi && gorevCubuguYenilendi != 0 && Volatile.Read(in tepside) == 1 && !SimgeEkle())
		{
			Ac();
		}
		return DefWindowProc(hWnd, msg, wParam, lParam);
	}

	internal static void TiklamaTaklidi()
	{
		Ac();
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint CreateWindowEx(int exStyle, string className, string windowName, int style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint DefWindowProc(nint hWnd, uint msg, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	private static extern int GetMessage(out MSG msg, nint hWnd, uint min, uint max);

	[DllImport("user32.dll")]
	private static extern bool TranslateMessage(ref MSG msg);

	[DllImport("user32.dll")]
	private static extern nint DispatchMessage(ref MSG msg);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint LoadImage(nint hInst, string name, uint type, int cx, int cy, uint load);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(nint hWnd, int cmd);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(nint hWnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern uint RegisterWindowMessage(string name);

	[DllImport("user32.dll")]
	private static extern bool ChangeWindowMessageFilterEx(nint hWnd, uint msg, uint action, nint info);
}
