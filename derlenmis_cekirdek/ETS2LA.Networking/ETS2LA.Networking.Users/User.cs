using System;

namespace ETS2LA.Networking.Users;

[Serializable]
public class User
{
	public Guid Id { get; set; } = Guid.Empty;

	public string Username { get; set; } = "Anonymous";

	public string JwtToken { get; set; } = string.Empty;

	public DateTime Expiry { get; set; } = DateTime.MinValue;

	public UserRole Role { get; set; }

	public Region Region { get; set; }

	public PaddleCustomer? Paddle { get; set; }
}
