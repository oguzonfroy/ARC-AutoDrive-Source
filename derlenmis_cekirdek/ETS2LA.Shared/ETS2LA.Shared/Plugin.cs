using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Logging;
using ETS2LA.Translations;

namespace ETS2LA.Shared;

public abstract class Plugin : IPlugin
{
	public abstract PluginInformation Info { get; }

	public bool _IsRunning { get; set; }

	public virtual float TickRate => 20f;

	public virtual void Init()
	{
	}

	public virtual void OnEnable()
	{
		_IsRunning = true;
		Task.Run((Action)RunningThread);
	}

	protected void RunningThread()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		double num = 1000.0 / (double)TickRate;
		double num2 = stopwatch.Elapsed.TotalMilliseconds;
		while (_IsRunning)
		{
			num = 1000.0 / (double)TickRate;
			num2 += num;
			try
			{
				Tick();
			}
			catch (Exception ex)
			{
				Logger.Error(T._("Error in plugin {0} Tick: {1}", Info.Name, ex.Message), "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Shared\\Shared.cs", 120);
			}
			if (num2 < stopwatch.Elapsed.TotalMilliseconds)
			{
				num2 = stopwatch.Elapsed.TotalMilliseconds;
			}
			double num3 = num2 - stopwatch.Elapsed.TotalMilliseconds;
			if (num3 > 1.0)
			{
				Thread.Sleep((int)(num3 - 1.0));
			}
			while (_IsRunning && stopwatch.Elapsed.TotalMilliseconds < num2)
			{
				Thread.SpinWait(10);
			}
		}
	}

	public virtual void Tick()
	{
	}

	public virtual void OnDisable()
	{
		_IsRunning = false;
	}

	public virtual void Shutdown()
	{
		_IsRunning = false;
	}
}
