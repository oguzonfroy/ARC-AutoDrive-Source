using ETS2LA.Translations;
using Hexa.NET.ImGui;

namespace ETS2LA.Overlay.Window;

internal class DemoWindow : InternalWindow
{
	public DemoWindow()
	{
		Definition = new WindowDefinition
		{
			Title = T._("Demo Window"),
			NoWindow = true
		};
		IsWindowOpen = false;
		Render = () =>
		{
			ImGui.ShowDemoWindow();
		};
	}
}
