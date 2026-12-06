using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ETS2LA.Networking.Settings;

namespace ETS2LA.Networking.News;

public class NewsApiClient
{
	private JsonSerializerOptions jsonOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public List<Article> Articles { get; private set; } = new List<Article>();

	public async Task FetchAvailableNewsAsync()
	{
		_ = 1;
		try
		{
			ApiServer? currentApiServer = NetworkingSettings.Current.CurrentApiServer;
			if (!currentApiServer.HasValue)
			{
				throw new InvalidOperationException("CurrentApiServer is not set.");
			}
			using HttpClient httpClient = new HttpClient();
			HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(currentApiServer.Value.BaseUrl + "/news");
			httpResponseMessage.EnsureSuccessStatusCode();
			Articles = JsonSerializer.Deserialize<List<Article>>(await httpResponseMessage.Content.ReadAsStringAsync(), jsonOptions) ?? new List<Article>();
		}
		catch
		{
		}
	}
}
