using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ETS2LA.Logging;
using ETS2LA.Networking.News;
using ETS2LA.Networking.Plugins;
using ETS2LA.Networking.Settings;
using ETS2LA.Networking.Updates;
using ETS2LA.Networking.Users;

namespace ETS2LA.Networking;

public class NetworkingClient
{
	private static readonly Lazy<NetworkingClient> _instance = new Lazy<NetworkingClient>(() => new NetworkingClient());

	private List<ApiServer> apiServers = new List<ApiServer>
	{
		new ApiServer
		{
			Name = "Global",
			BaseUrl = "https://api.ets2la.com/api/v1"
		},
		new ApiServer
		{
			Name = "China",
			BaseUrl = "https://api.ets2la.cn/api/v1"
		}
	};

	public bool TokenExpired;

	public static NetworkingClient Current => _instance.Value;

	public PluginApiClient Plugins { get; } = new PluginApiClient();

	public NewsApiClient News { get; } = new NewsApiClient();

	public UserApiClient UserClient { get; } = new UserApiClient();

	public NetworkingClient()
	{
		if (!NetworkingSettings.Current.CurrentApiServer.HasValue)
		{
			if (Updater.Current.GetSelectedSource().sourceName == "CNB")
			{
				NetworkingSettings.Current.CurrentApiServer = apiServers.FirstOrDefault((ApiServer s) => s.Name == "China", apiServers[0]);
			}
			else
			{
				NetworkingSettings.Current.CurrentApiServer = apiServers.FirstOrDefault((ApiServer s) => s.Name == "Global", apiServers[0]);
			}
			NetworkingSettings.Current.Save();
		}
		Plugins.FetchAvailablePluginsAsync();
		News.FetchAvailableNewsAsync();
		Task.Run(async () =>
		{
			try
			{
				User currentUser = NetworkingSettings.Current.CurrentUser;
				if (currentUser != null && !string.IsNullOrEmpty(currentUser.JwtToken))
				{
					UserInfoResponse? userInfoResponse = await UserClient.GetUserInfo(currentUser);
					if (userInfoResponse.HasValue)
					{
						NetworkingSettings.Current.CurrentUser = new User
						{
							Id = currentUser.Id,
							Username = userInfoResponse.Value.username,
							JwtToken = currentUser.JwtToken,
							Expiry = currentUser.Expiry,
							Role = userInfoResponse.Value.role,
							Paddle = userInfoResponse.Value.paddle
						};
						NetworkingSettings.Current.Save();
					}
					else
					{
						Logger.Warn("Failed to retrieve user info on startup, clearing current user. Please login again.", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Networking.cs", 67);
						NetworkingSettings.Current.CurrentUser = new User();
						NetworkingSettings.Current.Save();
						TokenExpired = true;
					}
				}
			}
			catch (Exception ex)
			{
				Logger.Warn("Failed to update user info on startup: " + ex.Message, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Networking\\Networking.cs", 76);
				NetworkingSettings.Current.CurrentUser = new User();
				NetworkingSettings.Current.Save();
				TokenExpired = true;
			}
		});
	}
}
