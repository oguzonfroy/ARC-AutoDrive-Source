using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ETS2LA.Networking.Settings;
using ETS2LA.Networking.Users;

namespace ETS2LA.Networking.News;

public class UserApiClient
{
	private JsonSerializerOptions jsonOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public async Task<UserInfoResponse?> GetUserInfo(User user)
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
			httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.JwtToken);
			HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(currentApiServer.Value.BaseUrl + "/user");
			httpResponseMessage.EnsureSuccessStatusCode();
			UserInfoResponse? result = JsonSerializer.Deserialize<UserInfoResponse>(await httpResponseMessage.Content.ReadAsStringAsync(), jsonOptions);
			if (!result.HasValue)
			{
				throw new InvalidOperationException("Failed to deserialize user info response.");
			}
			return result;
		}
		catch (Exception ex)
		{
			Console.WriteLine("GetUserInfo failed for user: " + user.Username + ". Exception: " + ex.Message);
		}
		return null;
	}

	public async Task<RegisterResponse?> Register(string username)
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
			StringContent content = new StringContent(JsonSerializer.Serialize(new { username }), Encoding.UTF8, "application/json");
			HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(currentApiServer.Value.BaseUrl + "/users/register", content);
			httpResponseMessage.EnsureSuccessStatusCode();
			RegisterResponse? result = JsonSerializer.Deserialize<RegisterResponse>(await httpResponseMessage.Content.ReadAsStringAsync(), jsonOptions);
			if (!result.HasValue)
			{
				throw new InvalidOperationException("Failed to deserialize register response.");
			}
			return result;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Registration failed for user: " + username + ". Exception: " + ex.Message);
			return new RegisterResponse
			{
				error = ex.Message
			};
		}
	}

	public async Task<User?> Login(string username, string otpcode)
	{
		_ = 2;
		try
		{
			ApiServer? currentApiServer = NetworkingSettings.Current.CurrentApiServer;
			if (!currentApiServer.HasValue)
			{
				throw new InvalidOperationException("CurrentApiServer is not set.");
			}
			using HttpClient httpClient = new HttpClient();
			StringContent content = new StringContent(JsonSerializer.Serialize(new { username, otpcode }), Encoding.UTF8, "application/json");
			HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(currentApiServer.Value.BaseUrl + "/users/login", content);
			httpResponseMessage.EnsureSuccessStatusCode();
			LoginResponse? loginResponse = JsonSerializer.Deserialize<LoginResponse>(await httpResponseMessage.Content.ReadAsStringAsync(), jsonOptions);
			if (!loginResponse.HasValue || !loginResponse.HasValue)
			{
				throw new InvalidOperationException("Failed to deserialize login response.");
			}
			LoginResponse login = loginResponse.Value;
			if (string.IsNullOrEmpty(login.token))
			{
				throw new InvalidOperationException("Login failed: token is null or empty.");
			}
			if (login.expiry == DateTime.MinValue)
			{
				throw new InvalidOperationException("Login failed: expiry is not set.");
			}
			UserInfoResponse? userInfoResponse = await GetUserInfo(new User
			{
				JwtToken = login.token
			});
			if (!userInfoResponse.HasValue)
			{
				throw new InvalidOperationException("Failed to retrieve user info after login.");
			}
			return new User
			{
				Id = Guid.Parse(userInfoResponse.Value.id),
				Username = userInfoResponse.Value.username,
				JwtToken = login.token,
				Expiry = login.expiry,
				Role = userInfoResponse.Value.role,
				Paddle = userInfoResponse.Value.paddle
			};
		}
		catch (Exception ex)
		{
			Console.WriteLine("Login failed for user: " + username + ". Exception: " + ex.Message);
		}
		return null;
	}

	public async Task<bool> Logout(User user)
	{
		try
		{
			ApiServer? currentApiServer = NetworkingSettings.Current.CurrentApiServer;
			if (!currentApiServer.HasValue)
			{
				throw new InvalidOperationException("CurrentApiServer is not set.");
			}
			using HttpClient httpClient = new HttpClient();
			httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.JwtToken);
			(await httpClient.PostAsync(currentApiServer.Value.BaseUrl + "/users/logout", null)).EnsureSuccessStatusCode();
			return true;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Logout failed for user: " + user.Username + ". Exception: " + ex.Message);
		}
		return false;
	}

	public async Task<bool> RemoveAccount(User user)
	{
		try
		{
			ApiServer? currentApiServer = NetworkingSettings.Current.CurrentApiServer;
			if (!currentApiServer.HasValue)
			{
				throw new InvalidOperationException("CurrentApiServer is not set.");
			}
			using HttpClient httpClient = new HttpClient();
			httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.JwtToken);
			(await httpClient.PostAsync(currentApiServer.Value.BaseUrl + "/users/remove", null)).EnsureSuccessStatusCode();
			return true;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Remove account failed for user: " + user.Username + ". Exception: " + ex.Message);
		}
		return false;
	}
}
