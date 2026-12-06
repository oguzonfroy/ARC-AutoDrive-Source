namespace ETS2LA.Networking.Users;

public struct UserInfoResponse
{
	public string id { get; set; }

	public string username { get; set; }

	public UserRole role { get; set; }

	public PaddleCustomer? paddle { get; set; }
}
