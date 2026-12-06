using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ETS2LA.Notifications;

public class NotificationHandler
{
	private static readonly Lazy<NotificationHandler> _instance = new Lazy<NotificationHandler>(() => new NotificationHandler());

	public static NotificationHandler Current => _instance.Value;

	public List<Notification> ActiveNotifications { get; private set; } = new List<Notification>();

	public event EventHandler<Notification> OnNotificationAdded;

	public event EventHandler<Notification> OnNotificationUpdated;

	public event EventHandler<string> OnNotificationRemoved;

	public NotificationHandler()
	{
		Thread thread = new Thread(NotificationTimeoutThread);
		thread.IsBackground = true;
		thread.Start();
	}

	public void UpdateNotification(Notification notification)
	{
		Notification notification2 = ActiveNotifications.FirstOrDefault((Notification x) => x.Id == notification.Id);
		if (notification2 != null)
		{
			notification2.Title = notification.Title;
			notification2.Content = notification.Content;
			notification2.Level = notification.Level;
			notification2.Progress = notification.Progress;
			notification2.IsProgressIndeterminate = notification.IsProgressIndeterminate;
			notification2.CloseAfter = notification.CloseAfter;
			notification2.ShowCloseButtonAfter = notification.ShowCloseButtonAfter;
			notification2.CreatedAt = DateTime.UtcNow;
			notification2.Actions = notification.Actions;
			OnNotificationUpdated?.Invoke(this, notification2);
		}
	}

	public void SendNotification(Notification notification)
	{
		if (ActiveNotifications.Any((Notification x) => x.Id == notification.Id))
		{
			UpdateNotification(notification);
			return;
		}
		ActiveNotifications.Add(notification);
		OnNotificationAdded?.Invoke(this, notification);
	}

	public void CloseNotification(string id)
	{
		for (int i = 0; i < ActiveNotifications.Count; i++)
		{
			Notification notification = ActiveNotifications[i];
			if (!(notification.Id != id))
			{
				try
				{
					ActiveNotifications.Remove(notification);
					OnNotificationRemoved?.Invoke(this, id);
					break;
				}
				catch
				{
					break;
				}
			}
		}
	}

	public void NotificationTimeoutThread()
	{
		while (true)
		{
			Thread.Sleep(1000);
			DateTime utcNow = DateTime.UtcNow;
			List<string> list = new List<string>();
			foreach (Notification activeNotification in ActiveNotifications)
			{
				if (activeNotification.CloseAfter > 0f && (utcNow - activeNotification.CreatedAt).TotalSeconds >= (double)activeNotification.CloseAfter)
				{
					list.Add(activeNotification.Id);
				}
			}
			foreach (string item in list)
			{
				CloseNotification(item);
			}
		}
	}

	public List<Notification> GetActiveNotifications()
	{
		return ActiveNotifications;
	}
}
