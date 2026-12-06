using System;
using System.Collections.Generic;

namespace ETS2LA.Networking.Users;

[Serializable]
public class PaddleCustomer
{
	public string CustomerId { get; set; } = string.Empty;

	public List<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
