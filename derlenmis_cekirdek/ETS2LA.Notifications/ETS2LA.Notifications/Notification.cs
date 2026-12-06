using System;
using System.Collections.Generic;

namespace ETS2LA.Notifications;

public class Notification
{
	public required string Id;

	public string Title = "";

	public string Content = "";

	public DateTime CreatedAt = DateTime.UtcNow;

	public NotificationLevel Level;

	public float Progress;

	public bool IsProgressIndeterminate;

	public float CloseAfter = 8f;

	public float ShowCloseButtonAfter;

	public List<NotificationAction> Actions = new List<NotificationAction>();
}
