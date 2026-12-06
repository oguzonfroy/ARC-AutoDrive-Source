using System.Collections.Generic;
using ETS2LA.Settings.Global;

namespace ETS2LA.Telemetry;

public static class AnonymousUser
{
	public static Dictionary<string, object> GetUserProperties()
	{
		string userId = UserSettings.Current.UserId;
		string displayLanguage = UserSettings.Current.DisplayLanguage;
		return new Dictionary<string, object>
		{
			{ "user.id", userId },
			{ "user.language", displayLanguage }
		};
	}
}
