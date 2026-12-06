using System;

namespace ETS2LA.Notifications;

public class NotificationAction
{
	public required string Label;

	public bool IsPrimary;

	public required Action Action;
}
