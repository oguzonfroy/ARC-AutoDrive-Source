using System.Numerics;
using ETS2LA.State;
using ETS2LA.Translations;
using Hexa.NET.ImGui;

namespace ETS2LA.Overlay.Window;

internal class StateWindow : InternalWindow
{
	private void Text(string text)
	{
		ImGui.TextColored(new Vector4(0.9f, 0.9f, 0.9f, 1f), text);
	}

	private void DescriptionText(string text)
	{
		ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), text);
	}

	private void ColoredBoolean(bool value, bool invert = false)
	{
		if (invert)
		{
			value = !value;
		}
		Vector4 col = (value ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(1f, 0.5f, 0.5f, 1f));
		if (invert)
		{
			value = !value;
		}
		ImGui.TextColored(col, value ? "Evet" : "Hayır");
	}

	public StateWindow()
	{
		Definition = new WindowDefinition
		{
			Title = T._("State Info"),
			Flags = ImGuiWindowFlags.AlwaysAutoResize
		};
		IsWindowOpen = false;
		Render = () =>
		{
			DescriptionText(T._("Assists Enabled: "));
			ImGui.SameLine();
			ColoredBoolean(ApplicationState.Current.EnableAssists);
			DescriptionText(T._("Assist Level: "));
			ImGui.SameLine();
			Text(ApplicationState.Current.DrivingModeTranslation[ApplicationState.Current.DrivingMode]);
			float desiredSpeed = ApplicationState.Current.DesiredSpeed;
			Units displayUnits = ApplicationState.Current.DisplayUnits;
			float num = UnitConversions.FromScientificUnits(UnitType.Speed, desiredSpeed, displayUnits);
			string unitAbbreviation = UnitConversions.GetUnitAbbreviation(UnitType.Speed, displayUnits);
			DescriptionText(T._("Desired Speed: "));
			ImGui.SameLine();
			Text(T._("{0} m/s ({1} in {2})", desiredSpeed.ToString("F1"), num.ToString("F1"), unitAbbreviation));
			DescriptionText(T._("Display Units: "));
			ImGui.SameLine();
			Text(ApplicationState.Current.DisplayUnitsTranslation[ApplicationState.Current.DisplayUnits]);
		};
	}
}
