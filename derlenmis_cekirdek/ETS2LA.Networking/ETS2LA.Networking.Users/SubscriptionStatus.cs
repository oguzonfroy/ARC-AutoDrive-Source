using System;

namespace ETS2LA.Networking.Users;

[Serializable]
public enum SubscriptionStatus
{
	Trialing,
	Active,
	PastDue,
	Paused,
	Canceled
}
