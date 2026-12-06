using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Controls;
using ETS2LA.Game.Telemetry;
using ETS2LA.Logging;
using ETS2LA.ML;
using ETS2LA.ML.Vision;
using ETS2LA.Overlay.AR;
using ETS2LA.Overlay.Window;
using ETS2LA.Shared;
using ETS2LA.State;
using ETS2LA.Translations;
using Hexa.NET.GLFW;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.GLFW;
using Hexa.NET.ImGui.Backends.OpenGL3;
using Hexa.NET.ImPlot;
using Hexa.NET.OpenGL;
using HexaGen.Runtime;

namespace ETS2LA.Overlay;

public class OverlayHandler
{
	private static readonly Lazy<OverlayHandler> _instance = new Lazy<OverlayHandler>(() => new OverlayHandler());

	public ControlDefinition Interact = new ControlDefinition
	{
		Id = "ETS2LA.Overlay.Interact",
		Name = T._("Overlay Interaction"),
		Description = T._("When this key is held, the overlay will receive mouse input and allow you to interact with it. NOTE: Interaction with items below the overlay is not possible during this time."),
		DefaultKeybind = "RightAlt",
		Type = ControlType.Boolean
	};

	public ARRenderer AR;

	private OverlaySettings overlaySettings;

	private bool isInteracting;

	private bool hasInteracted;

	private float bgOpacityTarget;

	private bool shutdown;

	private List<float> frameTimes = new List<float>();

	private List<double> remainingMs = new List<double>();

	private List<InternalWindow> windows = new List<InternalWindow>();

	private List<(Vector2 Min, Vector2 Max)> windowRects = new List<(Vector2, Vector2)>();

	public Dictionary<FontStyle, ImFontPtr> Fonts = new Dictionary<FontStyle, ImFontPtr>();

	private string glslVersion = "#version 150";

	private Hexa.NET.GLFW.GLFWwindowPtr glfwWindow;

	private ImGuiContextPtr imGuiContext;

	private ImPlotContextPtr ImPlotContext;

	private ImGuiIOPtr io;

	private GL gl;

	public List<Hexa.NET.GLFW.GLFWmonitorPtr>? Monitors;

	public List<GLFWvidmodePtr>? MonitorModes;

	public static OverlayHandler Current => _instance.Value;

	public bool IsOverlayFocused => isInteracting;

	public float AverageFrameTime
	{
		get
		{
			if (frameTimes.Count <= 0)
			{
				return 0f;
			}
			return frameTimes.Average();
		}
	}

	public float AverageRemainingTime
	{
		get
		{
			if (remainingMs.Count <= 0)
			{
				return 0f;
			}
			return (float)remainingMs.Average();
		}
	}

	// ARC: seçilen monitör (ayarlarda Ekran > Monitör); monitör listesi yoksa ana monitör
	private int SeciliMonitor => (Monitors != null && MonitorModes != null && Monitors.Count > 0) ? Math.Clamp(overlaySettings.MonitorIndex, 0, Math.Min(Monitors.Count, MonitorModes.Count) - 1) : -1;

	public float OverlayWidth => (SeciliMonitor >= 0) ? MonitorModes![SeciliMonitor].Width : GLFW.GetVideoMode(GLFW.GetPrimaryMonitor()).Width;

	public float OverlayHeight => (SeciliMonitor >= 0) ? MonitorModes![SeciliMonitor].Height : GLFW.GetVideoMode(GLFW.GetPrimaryMonitor()).Height;

	public float OverlayMonitorRefreshRate => (SeciliMonitor >= 0) ? MonitorModes![SeciliMonitor].RefreshRate : GLFW.GetVideoMode(GLFW.GetPrimaryMonitor()).RefreshRate;

	public bool PerformanceVisible
	{
		get
		{
			return overlaySettings.ShowPerformance;
		}
		set
		{
			overlaySettings.ShowPerformance = value;
			OverlaySettingsHandler.Current.Save();
		}
	}

	public OverlayHandler()
	{
		ControlsBackend.Current.RegisterControl(Interact);
		ControlsBackend.Current.On(Interact.Id, HandleInput);
		overlaySettings = OverlaySettingsHandler.Current.GetSettings();
		OverlaySettingsHandler.Current.OnSettingsUpdated += OnOverlaySettingsUpdated;
		Task.Factory.StartNew(RenderLoop, TaskCreationOptions.LongRunning);
		windows.Add(new ConsoleWindow());
		windows.Add(new DemoWindow());
		windows.Add(new StateWindow());
		if (MLSettings.Current.RenderVisionCameras)
		{
			windows.Add(new VisionCamerasWindow());
		}
		foreach (InternalWindow window in windows)
		{
			window.IsWindowOpen = overlaySettings.OpenWindows.Contains(window.Definition.Title);
		}
	}

	private static bool ArcPencereIzinli(InternalWindow w)
	{
		if (w.Definition.NoWindow.GetValueOrDefault(defaultValue: false))
		{
			return true;
		}
		if (w is VisionCamerasWindow)
		{
			return false;
		}
		string text = w.Definition.Title ?? "";
		if (!(text == "Internal Visualization") && !(text == T._("Internal Visualization")) && !text.Contains("ARC Vision", StringComparison.OrdinalIgnoreCase) && !text.Contains("Kabin", StringComparison.OrdinalIgnoreCase))
		{
			return text.Contains("Sürüş", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public List<(string Title, bool Open)> GetWindows()
	{
		lock (windows)
		{
			return (from w in windows
				where !(w is DemoWindow) && ArcPencereIzinli(w)
				select (Title: w.Definition.Title, IsWindowOpen: w.IsWindowOpen)).ToList();
		}
	}

	private List<InternalWindow> Snapshot()
	{
		lock (windows)
		{
			return windows.Where(ArcPencereIzinli).ToList();
		}
	}

	public void SetWindowOpen(string title, bool open)
	{
		lock (windows)
		{
			foreach (InternalWindow item in windows.Where((InternalWindow w) => w.Definition.Title == title))
			{
				item.IsWindowOpen = open;
			}
		}
		overlaySettings.OpenWindows.Remove(title);
		if (open)
		{
			overlaySettings.OpenWindows.Add(title);
		}
		OverlaySettingsHandler.Current.Save();
	}

	private void OnOverlaySettingsUpdated(OverlaySettings newSettings)
	{
		overlaySettings = newSettings;
	}

	private void HandleInput(object sender, ControlChangeEventArgs e)
	{
		bool flag = (bool)e.NewValue;
		if (overlaySettings.OverlayInteractionIsToggle)
		{
			if (flag && !hasInteracted)
			{
				isInteracting = !isInteracting;
				hasInteracted = true;
			}
			else if (!flag && hasInteracted)
			{
				hasInteracted = false;
			}
		}
		else if (flag != isInteracting)
		{
			isInteracting = flag;
		}
	}

	private void RenderLoop()
	{
		if (overlaySettings.DisableOverlay)
		{
			Logger.Error(T._("Overlay is disabled in settings, skipping initialization."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 221);
			AR = new ARRenderer(null);
			return;
		}
		if (!InitGLFW())
		{
			Logger.Error(T._("Failed to initialize overlay, OpenGL initialization failed."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 228);
			return;
		}
		GLFW.MakeContextCurrent(glfwWindow);
		gl = new GL(new BindingsContext(glfwWindow));
		if (MLSettings.Current.RenderVisionCameras)
		{
			VisionHandler.Current.Initialize(gl);
		}
		if (!InitImGui())
		{
			Logger.Error(T._("Failed to initialize overlay, ImGui initialization failed."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 239);
			return;
		}
		NativeMethods.TimeBeginPeriod(1u);
		Stopwatch stopwatch = Stopwatch.StartNew();
		int num = (int)OverlayMonitorRefreshRate;
		double num2 = 1000.0 / (double)num;
		double num3 = stopwatch.Elapsed.TotalMilliseconds;
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		while (GLFW.WindowShouldClose(glfwWindow) == 0 && !shutdown)
		{
			num2 = ((!overlaySettings.LimitFramerate) ? (1000.0 / (double)num) : (1000.0 / (double)overlaySettings.MaxFramerate));
			totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
			if (num3 < totalMilliseconds)
			{
				num3 = totalMilliseconds;
			}
			num3 += num2;
			if (!isInteracting && !CursorOverWindow())
			{
				ImGui.GetPlatformIO().Viewports[0].Flags |= ImGuiViewportFlags.NoInputs;
				bgOpacityTarget = 0f;
			}
			else
			{
				bgOpacityTarget = (isInteracting ? 0.5f : 0f);
			}
			GLFW.PollEvents();
			if (GLFW.GetWindowAttrib(glfwWindow, 131074) != 0)
			{
				ImGuiImplGLFW.Sleep(10);
				continue;
			}
			GLFW.MakeContextCurrent(glfwWindow);
			ImGuiImplOpenGL3.NewFrame();
			ImGuiImplGLFW.NewFrame();
			ImGui.NewFrame();
			if (MLSettings.Current.RenderVisionCameras)
			{
				VisionHandler.Current.Render();
			}
			gl.Viewport(0, 0, (int)OverlayWidth, (int)OverlayHeight);
			try
			{
				if (AR == null)
				{
					AR = new ARRenderer(gl);
					new DriveHud().Register();
					if (MLSettings.Current.RenderVisionCameras)
					{
						new VisionCamerasARRenderer().Register();
					}
				}
				bool paused = GameTelemetry.Current.GetCurrentData().paused;
				if (overlaySettings.RenderAR && (!overlaySettings.DontRenderWhenPaused || !paused))
				{
					AR.Render();
				}
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Error in AR rendering: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 326);
			}
			try
			{
				OnUIRender();
			}
			catch (Exception ex2)
			{
				Logger.Error(T._("Error rendering overlay: {0}", ex2.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 331);
			}
			ImGui.Render();
			gl.ClearColor(0f, 0f, 0f, bgOpacityTarget);
			gl.Clear(GLClearBufferMask.ColorBufferBit);
			try
			{
				AR.RenderShaders();
			}
			catch (Exception ex3)
			{
				Logger.Error(T._("Error in AR OpenGL pass: {0}", ex3.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 342);
			}
			ImGuiImplOpenGL3.RenderDrawData(ImGui.GetDrawData());
			if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
			{
				ImGui.UpdatePlatformWindows();
				ImGui.RenderPlatformWindowsDefault();
			}
			GLFW.SwapInterval(0);
			GLFW.SwapBuffers(glfwWindow);
			double num4 = num3 - stopwatch.Elapsed.TotalMilliseconds;
			if (num4 > 1.0)
			{
				Thread.Sleep((int)(num4 - 1.0));
			}
			while (stopwatch.Elapsed.TotalMilliseconds < num3)
			{
				Thread.SpinWait(10);
			}
			frameTimes.Add((float)(stopwatch.Elapsed.TotalMilliseconds - totalMilliseconds));
			if (frameTimes.Count > num)
			{
				frameTimes.RemoveAt(0);
			}
			remainingMs.Add(num4);
			if (remainingMs.Count > num)
			{
				remainingMs.RemoveAt(0);
			}
		}
		ImGuiImplOpenGL3.Shutdown();
		ImGuiImplOpenGL3.SetCurrentContext(null);
		ImGuiImplGLFW.Shutdown();
		ImGuiImplGLFW.SetCurrentContext(null);
		ImGui.DestroyContext();
		gl.Dispose();
		GLFW.DestroyWindow(glfwWindow);
		GLFW.Terminate();
	}

	private bool CursorOverWindow()
	{
		if (!NativeMethods.GetCursorPos(out var point))
		{
			return false;
		}
		Vector2 pos = new Vector2(point.X - 1, point.Y - 1);
		if (!ImGui.IsMouseDown(ImGuiMouseButton.Left) && !ImGui.IsMouseDown(ImGuiMouseButton.Right) && !windowRects.Any(((Vector2 Min, Vector2 Max) r) => pos.X >= r.Min.X - 8f && pos.Y >= r.Min.Y - 8f && pos.X <= r.Max.X + 8f && pos.Y <= r.Max.Y + 8f))
		{
			return false;
		}
		StringBuilder stringBuilder = new StringBuilder(64);
		NativeMethods.GetWindowTextW(NativeMethods.GetForegroundWindow(), stringBuilder, stringBuilder.Capacity);
		if ((stringBuilder.ToString().StartsWith("Euro Truck Simulator 2") || stringBuilder.ToString().StartsWith("American Truck Simulator")) && !GameTelemetry.Current.GetCurrentData().paused)
		{
			return false;
		}
		io.AddMousePosEvent(pos.X, pos.Y);
		return true;
	}

	private void RememberWindowRect()
	{
		Vector2 windowPos = ImGui.GetWindowPos();
		windowRects.Add((windowPos, windowPos + ImGui.GetWindowSize()));
	}

	private void OnUIRender()
	{
		windowRects.Clear();
		if (isInteracting)
		{
			ImGui.Begin(T._("Interaction Mode"), ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoBackground);
			ImGui.SetWindowPos(new Vector2(OverlayWidth / 2f - 60f, 10f), ImGuiCond.Always);
			ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1f), T._("Interaction Mode"));
			ImGui.Spacing();
			try
			{
				foreach (InternalWindow item in Snapshot())
				{
					bool isWindowOpen = item.IsWindowOpen;
					Vector4 col = (isWindowOpen ? new Vector4(0.5f, 0.6f, 0.5f, 1f) : new Vector4(0.6f, 0.5f, 0.5f, 1f));
					ImGui.TextColored(col, isWindowOpen ? "[X]" : "[   ]");
					ImGui.SameLine();
					ImGui.TextColored(col, T.L(item.Definition.Title));
					if (ImGui.IsItemHovered())
					{
						ImGui.SetTooltip(T._("Click to {0} this window", isWindowOpen ? T._("hide") : T._("show")));
					}
					if (ImGui.IsItemClicked())
					{
						SetWindowOpen(item.Definition.Title, !item.IsWindowOpen);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Error rendering interaction mode window controls: {0}", ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 445);
			}
			ImGui.End();
		}
		foreach (InternalWindow item2 in Snapshot())
		{
			RenderOverlayWindow(item2);
		}
	}

	private void RenderOverlayWindow(InternalWindow window)
	{
		try
		{
			if (!window.IsWindowOpen)
			{
				return;
			}
			if (window.Definition.NoWindow.GetValueOrDefault(defaultValue: false))
			{
				window.Render();
				return;
			}
			if (window.Definition.Width.HasValue || window.Definition.Height.HasValue)
			{
				int valueOrDefault = window.Definition.Width.GetValueOrDefault(480);
				int valueOrDefault2 = window.Definition.Height.GetValueOrDefault(320);
				if (valueOrDefault > 0 && valueOrDefault2 > 0)
				{
					ImGui.SetNextWindowSize(new Vector2(valueOrDefault, valueOrDefault2), ImGuiCond.FirstUseEver);
				}
			}
			if (window.Definition.SizingFunction.HasValue && window.Definition.SizingFunction.Value != null)
			{
				var (num, num2) = window.Definition.SizingFunction.Value();
				ImGui.SetNextWindowSize(new Vector2(num, num2), ImGuiCond.Always);
			}
			ImGui.SetNextWindowBgAlpha(window.Definition.Alpha.GetValueOrDefault(0.72f));
			ImGuiWindowFlags valueOrDefault3 = window.Definition.Flags.GetValueOrDefault(ImGuiWindowFlags.None);
			ImGui.Begin(T.L(window.Definition.Title) + "###" + window.Definition.Title, valueOrDefault3);
			if ((valueOrDefault3 & (ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove)) == 0)
			{
				RememberWindowRect();
				Vector2 vector = ImGui.GetWindowPos() + new Vector2(0f, ImGui.GetFrameHeight());
				uint colorU = ImGui.GetColorU32(new Vector4(0.545f, 0.361f, 0.965f, 1f));
				uint colorU2 = ImGui.GetColorU32(new Vector4(0.545f, 0.361f, 0.965f, 0f));
				ImGui.GetWindowDrawList().AddRectFilledMultiColor(vector, vector + new Vector2(ImGui.GetWindowWidth(), 2f), colorU, colorU2, colorU2, colorU);
			}
			if (window.Definition.X.HasValue || window.Definition.Y.HasValue)
			{
				int valueOrDefault4 = window.Definition.X.GetValueOrDefault((int)(OverlayWidth / 2f));
				int valueOrDefault5 = window.Definition.Y.GetValueOrDefault((int)(OverlayHeight / 2f));
				if (valueOrDefault4 >= 0 && valueOrDefault5 >= 0)
				{
					ImGui.SetWindowPos(new Vector2(valueOrDefault4, valueOrDefault5), ImGuiCond.Once);
				}
			}
			else
			{
				int num3 = (int)(OverlayWidth - ImGui.GetWindowWidth()) / 2;
				int num4 = (int)(OverlayHeight - ImGui.GetWindowHeight()) / 2;
				if (num3 >= 0 && num4 >= 0)
				{
					ImGui.SetWindowPos(new Vector2(num3, num4), ImGuiCond.FirstUseEver);
				}
			}
			if (window.Definition.LocationFunction.HasValue && window.Definition.LocationFunction.Value != null)
			{
				var (num5, num6) = window.Definition.LocationFunction.Value();
				ImGui.SetWindowPos(new Vector2(num5, num6), ImGuiCond.Always);
			}
			if (ImGui.IsWindowCollapsed())
			{
				ImGui.End();
				return;
			}
			try
			{
				RenderWindowContextMenu(window);
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Error rendering context menu for window {0}: {1}", window.Definition.Title, ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 561);
			}
			try
			{
				window.Render();
			}
			catch (Exception ex2)
			{
				Logger.Error(T._("Error rendering window {0}: {1}", window.Definition.Title, ex2.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 569);
			}
			ImGui.End();
		}
		catch (Exception ex3)
		{
			try
			{
				ImGui.End();
			}
			catch
			{
			}
			Logger.Error(T._("Error rendering window {0}: {1}", window.Definition.Title, ex3.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 578);
		}
	}

	private unsafe void RenderWindowContextMenu(InternalWindow window)
	{
		if (ImGui.BeginPopupContextWindow((byte*)null, ImGuiPopupFlags.MouseButtonRight))
		{
			RememberWindowRect();
			window.RenderContextMenu();
			if (ImGui.MenuItem(T._("Close")))
			{
				SetWindowOpen(window.Definition.Title, open: false);
			}
			ImGui.EndPopup();
		}
	}

	private static void ApplyArcTheme(ImGuiStylePtr style)
	{
		style.WindowRounding = 12f;
		style.ChildRounding = 8f;
		style.PopupRounding = 8f;
		style.FrameRounding = 6f;
		style.GrabRounding = 6f;
		style.ScrollbarRounding = 6f;
		style.WindowBorderSize = 1f;
		style.WindowPadding = new Vector2(12f, 10f);
		style.FramePadding = new Vector2(8f, 6f);
		style.ScrollbarSize = 10f;
		Span<Vector4> colors = style.Colors;
		colors[0] = Hex(15526389u);
		colors[1] = Hex(9077664u);
		colors[2] = Hex(1249562u);
		colors[3] = Hex(1249562u, 0f);
		colors[4] = Hex(1512224u, 0.96f);
		colors[5] = Hex(9133302u, 0.35f);
		colors[10] = Hex(2037811u, 0.75f);
		colors[11] = Hex(2760517u, 0.85f);
		colors[12] = Hex(2037811u, 0.6f);
		colors[7] = Hex(1841191u, 0.8f);
		colors[8] = Hex(2760517u);
		colors[9] = Hex(4988309u);
		colors[21] = Hex(2760517u);
		colors[22] = Hex(4988309u);
		colors[23] = Hex(9133302u);
		colors[24] = Hex(2760517u);
		colors[25] = Hex(4988309u);
		colors[26] = Hex(9133302u);
		colors[18] = Hex(10980346u);
		colors[19] = Hex(9133302u);
		colors[20] = Hex(10980346u);
		colors[27] = Hex(2892608u);
		colors[14] = Hex(1249562u, 0f);
		colors[15] = Hex(2892608u);
		colors[16] = Hex(4988309u);
		colors[17] = Hex(9133302u);
		colors[30] = Hex(9133302u, 0.45f);
		colors[31] = Hex(10980346u, 0.8f);
		colors[32] = Hex(10980346u);
		static Vector4 Hex(uint rgb, float a = 1f)
		{
			return new Vector4((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, a);
		}
	}

	private unsafe bool InitImGui()
	{
		imGuiContext = ImGui.CreateContext();
		ImGui.SetCurrentContext(imGuiContext);
		ImPlot.SetImGuiContext(imGuiContext);
		ImPlotContext = ImPlot.CreateContext();
		ImPlot.SetCurrentContext(ImPlotContext);
		io = ImGui.GetIO();
		io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
		io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;
		io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
		if (OverlaySettingsHandler.Current.GetSettings().SupportMultipleViewports)
		{
			io.ConfigFlags |= ImGuiConfigFlags.ViewportsEnable;
		}
		ImGui.StyleColorsDark();
		ImGuiStylePtr style = ImGui.GetStyle();
		ApplyArcTheme(style);
		io.IniFilename = (byte*)Marshal.StringToCoTaskMemUTF8(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ETS2LA", "imgui.ini"));
		float contentScaleForMonitor = ImGuiImplGLFW.GetContentScaleForMonitor(Unsafe.BitCast<Hexa.NET.GLFW.GLFWmonitorPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWmonitorPtr>((SeciliMonitor >= 0) ? Monitors![SeciliMonitor] : GLFW.GetPrimaryMonitor()));
		style.ScaleAllSizes(contentScaleForMonitor);
		style.FontScaleDpi = contentScaleForMonitor;
		io.ConfigDpiScaleFonts = true;
		io.ConfigDpiScaleViewports = true;
		Language displayLanguage = StateSettingsHandler.Current.GetSettings().DisplayLanguage;
		string text = "Geist";
		switch (displayLanguage.EnglishName)
		{
		case "Japanese":
			text = "NotoSansJP";
			break;
		case "Chinese (Simplified)":
			text = "NotoSansSC";
			break;
		case "Chinese (Traditional)":
			text = "NotoSansTC";
			break;
		case "Korean":
			text = "NotoSansKR";
			break;
		case "Thai":
			text = "NotoSansThai";
			break;
		case "Vietnamese":
			text = "NotoSans";
			break;
		}
		if (!Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Fonts", text)))
		{
			text = "NotoSans";
		}
		List<Tuple<FontStyle, string>> list = new List<Tuple<FontStyle, string>>();
		InlineArray5<string> buffer = default;
		buffer[0] = AppDomain.CurrentDomain.BaseDirectory;
		buffer[1] = "Assets";
		buffer[2] = "Fonts";
		buffer[3] = text ?? "";
		buffer[4] = text + "-Medium.ttf";
		list.Add(new Tuple<FontStyle, string>(FontStyle.Medium, Path.Combine(buffer)));
		InlineArray5<string> buffer2 = default;
		buffer2[0] = AppDomain.CurrentDomain.BaseDirectory;
		buffer2[1] = "Assets";
		buffer2[2] = "Fonts";
		buffer2[3] = text ?? "";
		buffer2[4] = text + "-Regular.ttf";
		list.Add(new Tuple<FontStyle, string>(FontStyle.Regular, Path.Combine(buffer2)));
		InlineArray5<string> buffer3 = default;
		buffer3[0] = AppDomain.CurrentDomain.BaseDirectory;
		buffer3[1] = "Assets";
		buffer3[2] = "Fonts";
		buffer3[3] = text ?? "";
		buffer3[4] = text + "-SemiBold.ttf";
		list.Add(new Tuple<FontStyle, string>(FontStyle.SemiBold, Path.Combine(buffer3)));
		InlineArray5<string> buffer4 = default;
		buffer4[0] = AppDomain.CurrentDomain.BaseDirectory;
		buffer4[1] = "Assets";
		buffer4[2] = "Fonts";
		buffer4[3] = text ?? "";
		buffer4[4] = text + "-Bold.ttf";
		list.Add(new Tuple<FontStyle, string>(FontStyle.Bold, Path.Combine(buffer4)));
		List<Tuple<FontStyle, string>> list2 = list;
		for (int i = 0; i < list2.Count; i++)
		{
			string item = list2[i].Item2;
			if (!File.Exists(item))
			{
				Logger.Error(T._("Font file not found at {0}", item), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 728);
			}
			else
			{
				ImFont* handle = io.Fonts.AddFontFromFileTTF(item, overlaySettings.BaseFontSize);
				ImFontPtr value = new ImFontPtr(handle);
				Fonts[list2[i].Item1] = value;
			}
		}
		ImGuiImplGLFW.SetCurrentContext(imGuiContext);
		if (!ImGuiImplGLFW.InitForOpenGL(Unsafe.BitCast<Hexa.NET.GLFW.GLFWwindowPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWwindowPtr>(glfwWindow), installCallbacks: true))
		{
			Logger.Error(T._("Failed to init ImGui Impl GLFW"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 740);
			GLFW.Terminate();
			return false;
		}
		ImGuiImplOpenGL3.SetCurrentContext(imGuiContext);
		if (!ImGuiImplOpenGL3.Init(glslVersion))
		{
			Logger.Error(T._("Failed to init ImGui Impl OpenGL3"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 748);
			GLFW.Terminate();
			return false;
		}
		gl.Enable(GLEnableCap.Blend);
		gl.BlendFunc(GLBlendingFactor.SrcAlpha, GLBlendingFactor.OneMinusSrcAlpha);
		gl.ClearColor(0f, 0f, 0f, 0f);
		return true;
	}

	private unsafe bool InitGLFW()
	{
		GLFW.SetErrorCallback((int error, byte* description) =>
		{
		});
		Logger.Info(T._("Initializing GLFW Version: {0}", Utils.DecodeStringUTF8(GLFW.GetVersionString())), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 773);
		string? environmentVariable = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE");
		string environmentVariable2 = Environment.GetEnvironmentVariable("GLFW_USE_WAYLAND");
		if (environmentVariable == "wayland" && environmentVariable2 == "0")
		{
			GLFW.InitHint(327683, 393220);
		}
		Logger.Info(T._("Initializing GLFW..."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 785);
		GLFW.Init();
		GLFW.WindowHint(139266, 3);
		GLFW.WindowHint(139267, 2);
		GLFW.WindowHint(139272, 204801);
		GLFW.WindowHint(131082, 1);
		GLFW.WindowHint(131077, 0);
		GLFW.WindowHint(131079, 1);
		GLFW.WindowHint(131073, 0);
		GLFW.WindowHint(131084, 0);
		GLFW.WindowHint(131076, 0);
		int num = 0;
		GLFWmonitorPtrPtr monitors = GLFW.GetMonitors(&num);
		for (int num2 = 0; num2 < num && monitors[num2] != null; num2++)
		{
			Logger.Info(T._("Monitor {0}: {1}", num2, Utils.DecodeStringUTF8(GLFW.GetMonitorName(monitors[num2]))), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 631);
			if (Monitors == null)
			{
				Monitors = new List<Hexa.NET.GLFW.GLFWmonitorPtr>();
			}
			Monitors.Add(monitors[num2]);
			if (MonitorModes == null)
			{
				MonitorModes = new List<GLFWvidmodePtr>();
			}
			MonitorModes.Add(GLFW.GetVideoMode(monitors[num2]));
		}
		if (Monitors == null || Monitors.Count == 0)
		{
			Logger.Error(T._("No monitors detected, overlay cannot be initialized."), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 640);
			return false;
		}
		int index = Math.Clamp(overlaySettings.MonitorIndex, 0, Monitors.Count - 1);
		Hexa.NET.GLFW.GLFWmonitorPtr monitor = Monitors[index];
		GLFWvidmodePtr gLFWvidmodePtr = MonitorModes[index];
		glfwWindow = GLFW.CreateWindow(gLFWvidmodePtr.Width - 2, gLFWvidmodePtr.Height - 2, "ARC ETS2 Auto Drive Overlay", null, null);
		if (glfwWindow.IsNull)
		{
			Logger.Error(T._("Failed to create GLFW window"), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 815);
			GLFW.Terminate();
			return false;
		}
		int num3 = 0;
		int num4 = 0;
		GLFW.GetMonitorPos(monitor, &num3, &num4);
		GLFW.SetWindowPos(glfwWindow, num3 + 1, num4 + 1);
		NativeMethods.KeepOutOfTaskSwitcher("ARC ETS2 Auto Drive Overlay");
		GLFW.ShowWindow(glfwWindow);
		return true;
	}

	public void RegisterWindow(WindowDefinition def, Action renderAction, Optional<Action> renderContextMenuAction = default(Optional<Action>))
	{
		if (overlaySettings.DisableOverlay)
		{
			Logger.Warn(T._("Overlay is disabled in settings, skipping window registration for {0}.", def.Title), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\Overlay.cs", 833);
			return;
		}
		foreach (InternalWindow window in windows)
		{
			if (window.Definition.Title == def.Title)
			{
				window.Definition = def;
				window.Render = renderAction;
				window.RenderContextMenu = renderContextMenuAction.GetValueOrDefault(() =>
				{
				});
				return;
			}
		}
		ExternalWindow externalWindow = new ExternalWindow(def, renderAction, renderContextMenuAction.GetValueOrDefault(() =>
		{
		}));
		externalWindow.IsWindowOpen = overlaySettings.OpenWindows.Contains(def.Title);
		lock (windows)
		{
			windows.Add(externalWindow);
		}
	}

	public void UnregisterWindow(WindowDefinition def)
	{
		lock (windows)
		{
			windows.RemoveAll((InternalWindow w) => w.Definition.Title == def.Title);
		}
	}

	public void OpenWindow(string windowName)
	{
	}

	public void CloseWindow(string windowName)
	{
		InternalWindow internalWindow = windows.FirstOrDefault((InternalWindow w) => w.Definition.Title == windowName);
		if (internalWindow != null)
		{
			internalWindow.IsWindowOpen = false;
		}
	}

	public void Shutdown()
	{
		shutdown = true;
		VisionHandler.Current.Shutdown();
	}
}
