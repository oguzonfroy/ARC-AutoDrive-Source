using Velopack.Sources;

namespace ETS2LA.Networking.Updates;

public class UpdaterSource
{
	public IUpdateSource source;

	public string sourceName;

	public UpdaterSource(IUpdateSource source, string sourceName)
	{
		this.source = source;
		this.sourceName = sourceName;
	}
}
