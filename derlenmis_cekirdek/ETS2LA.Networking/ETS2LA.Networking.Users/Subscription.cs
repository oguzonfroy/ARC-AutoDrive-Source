using System;

namespace ETS2LA.Networking.Users;

[Serializable]
public class Subscription
{
	public string SubscriptionId { get; set; } = string.Empty;

	public SubscriptionStatus SubscriptionStatus { get; set; }

	public string ProductId { get; set; } = string.Empty;

	public DateTime ScheduledChangeAt { get; set; } = DateTime.MinValue;

	public DateTime UpdatedAt { get; set; } = DateTime.MinValue;
}
