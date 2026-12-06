using System;

namespace ETS2LA.Networking.Users;

public struct LoginResponse
{
	public string token { get; set; }

	public DateTime expiry { get; set; }
}
