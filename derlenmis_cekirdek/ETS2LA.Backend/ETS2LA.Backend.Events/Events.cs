using System;
using System.Collections.Generic;
using ETS2LA.Logging;
using ETS2LA.Shared;

namespace ETS2LA.Backend.Events;

public class Events : IEventBus
{
	private static readonly Lazy<Events> _instance = new Lazy<Events>(() => new Events());

	private static readonly Dictionary<string, List<Delegate>> _subscribers = new Dictionary<string, List<Delegate>>();

	private static readonly object _lock = new object();

	public static Events Current => _instance.Value;

	public void Subscribe<T>(string topic, Action<T> handler)
	{
		lock (_lock)
		{
			if (!_subscribers.TryGetValue(topic, out var value))
			{
				value = new List<Delegate>();
				_subscribers[topic] = value;
			}
			value.Add(handler);
		}
	}

	public void Unsubscribe<T>(string topic, Action<T> handler)
	{
		lock (_lock)
		{
			if (_subscribers.TryGetValue(topic, out var value))
			{
				value.Remove(handler);
			}
		}
	}

	public void Publish<T>(string topic, T data)
	{
		Delegate[] array;
		lock (_lock)
		{
			if (!_subscribers.TryGetValue(topic, out var value) || value.Count == 0)
			{
				return;
			}
			array = value.ToArray();
		}
		Delegate[] array2 = array;
		foreach (Delegate obj in array2)
		{
			try
			{
				if (obj is Action<T> action)
				{
					action(data);
					continue;
				}
				obj.DynamicInvoke(data);
			}
			catch (Exception value2)
			{
				Logger.Error($"Error while publishing event on topic '{topic}': {value2}", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Backend\\EventBus\\Bus.cs", 67);
			}
		}
	}
}
