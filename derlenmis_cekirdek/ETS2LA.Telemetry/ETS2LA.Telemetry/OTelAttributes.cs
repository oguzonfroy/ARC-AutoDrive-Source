using System.Collections.Generic;
using System.Linq;

namespace ETS2LA.Telemetry;

public static class OTelAttributes
{
	public static Dictionary<string, object> GetAttributes()
	{
		return new Dictionary<string, object>().Concat(HardwareInfo.GetSystemSpecs()).Concat(AnonymousUser.GetUserProperties()).ToDictionary((KeyValuePair<string, object> kv) => kv.Key, (KeyValuePair<string, object> kv) => kv.Value);
	}
}
