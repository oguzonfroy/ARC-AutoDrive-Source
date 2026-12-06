using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Photino.NET;

namespace ETS2LA.UI;

/// <summary>
///  ARC: Auto Drive penceresi küçültülünce görev çubuğundan kalkar, sağ alttaki sistem tepsisine simgesi gelir; simgeye
///  tıklayınca pencere geri açılır ve simge kalkar. Tepsi mesajları kendi iş parçacığındaki görünmez pencereye gelir,
///  pencereyi açmak Photino'nun kendi iş parçacığında (Invoke) yapılır. Menü tuşuyla açılırsa da simge kaldırılır.
/// </summary>
internal static class ArcTepsi
{
	private const int WM_USER = 0x400, CAGRI = WM_USER + 77, WM_LBUTTONUP = 0x202, WM_LBUTTONDBLCLK = 0x203, WM_RBUTTONUP = 0x205;
	private const int NIN_SELECT = WM_USER, NIN_KEYSELECT = WM_USER + 1;
	private const uint NIM_ADD = 0, NIM_DELETE = 2, NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4;
	private const int SW_HIDE = 0, SW_RESTORE = 9;

	private static PhotinoWindow? pencere;
	private static IntPtr ikon, mesajPenceresi;
	private static int tepside; // 1: simge tepside, pencere gizli

	private static uint gorevCubuguYenilendi;
	private static WndProc? islemci; // çöp toplayıcı yerel çağrıyı silmesin
	private static readonly ManualResetEventSlim hazir = new ManualResetEventSlim(false);

	public static void Bagla(PhotinoWindow w, string ikonDosyasi)
	{
		pencere = w;
		try
		{
			ikon = LoadImage(IntPtr.Zero, Path.GetFullPath(ikonDosyasi), 1, 0, 0, 0x10 | 0x40); // IMAGE_ICON, LR_LOADFROMFILE | LR_DEFAULTSIZE
		}
		catch
		{
			ikon = IntPtr.Zero;
		}
		Thread t = new Thread(Dongu) { IsBackground = true, Name = "ARC tepsi" };
		t.SetApartmentState(ApartmentState.STA);
		t.Start();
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
		AppDomain.CurrentDomain.ProcessExit += (object? s, EventArgs e) => SimgeyiKaldir();
	}

	private static void TepsiyeIn()
	{
		PhotinoWindow? w = pencere;
		// Tepsi kurulamadıysa pencere eskisi gibi görev çubuğunda küçük kalır; asla kaybolmaz.
		if (w == null || !hazir.Wait(2000) || mesajPenceresi == IntPtr.Zero || Interlocked.Exchange(ref tepside, 1) == 1)
		{
			return;
		}
		if (!SimgeEkle())
		{
			Interlocked.Exchange(ref tepside, 0);
			return;
		}
		ShowWindow(w.WindowHandle, SW_HIDE);
	}

	/// <summary>Simgeyi tepsiye koyar; görev çubuğu yoksa (Gezgin kapalı, başka masaüstü) false döner.</summary>
	private static bool SimgeEkle()
	{
		NOTIFYICONDATA veri = Veri();
		veri.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
		veri.uCallbackMessage = CAGRI;
		veri.hIcon = ikon;
		veri.szTip = "ARC ETS2 Auto Drive";
		return Shell_NotifyIcon(NIM_ADD, ref veri);
	}

	/// <summary>ARC.DriveAssist'teki oyun içi durum çubuğu yalnız pencere küçükken / tepsideyken görünür.</summary>
	private static void Yayinla(bool kucuk)
	{
		try
		{
			ETS2LA.Backend.Events.Events.Current.Publish("ARC.UI.Minimized", kucuk);
		}
		catch
		{
		}
	}

	private static void Ac()
	{
		PhotinoWindow? w = pencere;
		if (w == null || Volatile.Read(ref tepside) == 0)
		{
			return;
		}
		SimgeyiKaldir();
		Yayinla(kucuk: false);
		w.Invoke(() =>
		{
			ShowWindow(w.WindowHandle, SW_RESTORE);
			SetForegroundWindow(w.WindowHandle);
		});
	}

	private static void SimgeyiKaldir()
	{
		if (Interlocked.Exchange(ref tepside, 0) == 0)
		{
			return;
		}
		NOTIFYICONDATA veri = Veri();
		Shell_NotifyIcon(NIM_DELETE, ref veri);
	}

	private static NOTIFYICONDATA Veri()
	{
		return new NOTIFYICONDATA
		{
			cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
			hWnd = mesajPenceresi,
			uID = 1,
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
			WNDCLASSEX sinif = new WNDCLASSEX
			{
				cbSize = Marshal.SizeOf<WNDCLASSEX>(),
				lpfnWndProc = Marshal.GetFunctionPointerForDelegate(islemci),
				hInstance = GetModuleHandle(null),
				lpszClassName = "ARCAutoDriveTepsi"
			};
			RegisterClassEx(ref sinif);
			gorevCubuguYenilendi = RegisterWindowMessage("TaskbarCreated");
			// Yalnız mesaj alan (HWND_MESSAGE) pencere TaskbarCreated yayınını almaz; gizli bir üst düzey pencere kullanılır.
			mesajPenceresi = CreateWindowEx(0, "ARCAutoDriveTepsi", "", unchecked((int)0x80000000), 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, sinif.hInstance, IntPtr.Zero); // WS_POPUP, görünmez
			if (mesajPenceresi != IntPtr.Zero)
			{
				ChangeWindowMessageFilterEx(mesajPenceresi, gorevCubuguYenilendi, 1, IntPtr.Zero); // yönetici olarak açıldıysa da gelsin
			}
		}
		finally
		{
			hazir.Set();
		}
		if (mesajPenceresi == IntPtr.Zero)
		{
			return;
		}
		while (GetMessage(out MSG m, IntPtr.Zero, 0, 0) > 0)
		{
			TranslateMessage(ref m);
			DispatchMessage(ref m);
		}
	}

	private static IntPtr Islem(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
	{
		if (msg == CAGRI)
		{
			int olay = (int)(lParam.ToInt64() & 0xFFFF);
			if (olay == WM_LBUTTONUP || olay == WM_LBUTTONDBLCLK || olay == WM_RBUTTONUP || olay == NIN_SELECT || olay == NIN_KEYSELECT)
			{
				Ac();
			}
			return IntPtr.Zero;
		}
		// Gezgin yeniden başladıysa simge silinmiştir; pencere gizliyken simge geri konmazsa program kaybolurdu.
		if (msg == gorevCubuguYenilendi && gorevCubuguYenilendi != 0 && Volatile.Read(ref tepside) == 1 && !SimgeEkle())
		{
			Ac();
		}
		return DefWindowProc(hWnd, msg, wParam, lParam);
	}

	/// <summary>Test için: simgeye tıklanmış gibi pencereyi açar.</summary>
	internal static void TiklamaTaklidi() => Ac();

	internal static bool Tepside => Volatile.Read(ref tepside) == 1;

	private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct NOTIFYICONDATA
	{
		public int cbSize;
		public IntPtr hWnd;
		public uint uID;
		public uint uFlags;
		public int uCallbackMessage;
		public IntPtr hIcon;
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
		public IntPtr hBalloonIcon;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WNDCLASSEX
	{
		public int cbSize;
		public uint style;
		public IntPtr lpfnWndProc;
		public int cbClsExtra;
		public int cbWndExtra;
		public IntPtr hInstance;
		public IntPtr hIcon;
		public IntPtr hCursor;
		public IntPtr hbrBackground;
		public string? lpszMenuName;
		public string lpszClassName;
		public IntPtr hIconSm;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MSG
	{
		public IntPtr hwnd;
		public uint message;
		public IntPtr wParam;
		public IntPtr lParam;
		public uint time;
		public int ptX;
		public int ptY;
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateWindowEx(int exStyle, string className, string windowName, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern int GetMessage(out MSG msg, IntPtr hWnd, uint min, uint max);

	[DllImport("user32.dll")]
	private static extern bool TranslateMessage(ref MSG msg);

	[DllImport("user32.dll")]
	private static extern IntPtr DispatchMessage(ref MSG msg);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr LoadImage(IntPtr hInst, string name, uint type, int cx, int cy, uint load);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int cmd);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern uint RegisterWindowMessage(string name);

	[DllImport("user32.dll")]
	private static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, uint msg, uint action, IntPtr info);
}
