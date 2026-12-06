using System.Numerics;
using ETS2LA.ML.Vision;
using ETS2LA.Translations;
using Hexa.NET.ImGui;

namespace ETS2LA.Overlay.Window;

internal class VisionCamerasWindow : InternalWindow
{
	public unsafe VisionCamerasWindow()
	{
		Definition = new WindowDefinition
		{
			Title = T._("Vision Cameras"),
			Flags = ImGuiWindowFlags.AlwaysAutoResize
		};
		IsWindowOpen = false;
		Render = () =>
		{
			if (ImGui.BeginTable("CameraTable", 3, ImGuiTableFlags.NoPadInnerX))
			{
				int num = 0;
				foreach (VirtualCamera camera in VisionHandler.Current.Cameras)
				{
					ImGui.TableNextColumn();
					ImGui.Text(T._("Camera {0} ({1}x{2})", camera.Name, camera.Width, camera.Height));
					ImTextureID texId = new ImTextureID((nint)camera.TextureId);
					ImGui.Image(new ImTextureRef(null, texId), new Vector2(camera.Width, camera.Height));
					num++;
				}
				ImGui.EndTable();
			}
		};
	}
}
