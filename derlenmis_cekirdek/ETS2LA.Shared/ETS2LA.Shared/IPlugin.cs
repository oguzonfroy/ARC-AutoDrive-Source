namespace ETS2LA.Shared;

public interface IPlugin
{
	PluginInformation Info { get; }

	bool _IsRunning { get; set; }

	void Init();

	void OnEnable();

	void Tick();

	void OnDisable();

	void Shutdown();
}
