using System;
using ETS2LA.Shared;
using Hexa.NET.ImGui;

namespace ETS2LA.Overlay;

public struct WindowDefinition
{
	public string Title;

	public Optional<ImGuiWindowFlags> Flags;

	public Optional<int> Width;

	public Optional<int> Height;

	public Optional<Func<(int, int)>> SizingFunction;

	public Optional<int> X;

	public Optional<int> Y;

	public Optional<Func<(int, int)>> LocationFunction;

	public Optional<float> Alpha;

	public Optional<bool> Open;

	public Optional<bool> NoWindow;
}
