using System;

namespace ETS2LA.Overlay.Window;

internal class InternalWindow
{
	public WindowDefinition Definition;

	public Action Render = () =>
	{
	};

	public Action RenderContextMenu = () =>
	{
	};

	public bool IsWindowOpen = true;
}
