using System;

namespace ETS2LA.Overlay.Window;

internal class ExternalWindow : InternalWindow
{
	public ExternalWindow(WindowDefinition definition, Action renderAction, Action renderContextMenuAction)
	{
		Definition = definition;
		Render = renderAction;
		RenderContextMenu = renderContextMenuAction;
	}
}
