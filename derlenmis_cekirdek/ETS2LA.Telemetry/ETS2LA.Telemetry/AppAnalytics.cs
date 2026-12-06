using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;

namespace ETS2LA.Telemetry;

public static class AppAnalytics
{
	private static readonly Meter AnalyticsMeter = new Meter("ETS2LA.Analytics");

	private static readonly Counter<long> HeartbeatCounter = AnalyticsMeter.CreateCounter<long>("app.heartbeat", null, "Keeps track of uptime ticks (so that we can track active users over time).");

	private static readonly Counter<long> EventCounter = AnalyticsMeter.CreateCounter<long>("app.event", null, "Counts the number of events triggered.");

	public static Activity? SessionActivity { get; private set; }

	public static void Pulse()
	{
		HeartbeatCounter.Add(1L);
	}

	public static void LogEvent(string eventName, Dictionary<string, string>? customTags = null)
	{
		Dictionary<string, object> dictionary = OTelAttributes.GetAttributes().ToDictionary((KeyValuePair<string, object> kv) => kv.Key, (KeyValuePair<string, object> kv) => kv.Value);
		dictionary.Add("event.name", eventName);
		if (customTags != null)
		{
			foreach (KeyValuePair<string, string> customTag in customTags)
			{
				dictionary[customTag.Key] = customTag.Value;
			}
		}
		KeyValuePair<string, object>[] tags = dictionary.Select((KeyValuePair<string, object> kv) => new KeyValuePair<string, object>(kv.Key, kv.Value)).ToArray();
		EventCounter.Add(1L, tags);
	}
}
