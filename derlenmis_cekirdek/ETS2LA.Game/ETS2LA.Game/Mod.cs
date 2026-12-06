namespace ETS2LA.Game;

public class Mod
{
	public required string Path { get; set; }

	public required bool Load { get; set; }

	public int Priority { get; set; }
}
