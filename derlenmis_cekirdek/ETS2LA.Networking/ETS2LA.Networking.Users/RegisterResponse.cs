namespace ETS2LA.Networking.Users;

public struct RegisterResponse
{
	public string id { get; set; }

	public string authUrl { get; set; }

	public string authQrCode { get; set; }

	public string? error { get; set; }
}
