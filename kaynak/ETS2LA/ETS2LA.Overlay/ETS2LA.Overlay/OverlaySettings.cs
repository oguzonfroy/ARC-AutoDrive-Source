using System;
using System.Collections.Generic;

namespace ETS2LA.Overlay;

[Serializable]
public class OverlaySettings
{
	public bool LimitFramerate = true;

	public int MaxFramerate = 30;

	public bool SupportMultipleViewports;

	public bool OverlayInteractionIsToggle = true;

	public bool DisableOverlay;

	public int BaseFontSize = 18;

	public bool AllowWayland;

	public int MonitorIndex;

	public List<string> OpenWindows = new List<string>();

	public bool ShowPerformance;

	public bool ShowDriveHud = true;

	public bool ShowRoadArrows;

	public string RoadArrowColor = "#FFFFFF";

	public bool RenderAR = true;

	public bool SimplifiedGraphics;

	public bool DontRenderWhenPaused = true;

	public float MaxARDistance = 150f;
}
