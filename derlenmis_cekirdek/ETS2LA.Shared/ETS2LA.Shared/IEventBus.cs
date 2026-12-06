using System;

namespace ETS2LA.Shared;

public interface IEventBus
{
	void Subscribe<T>(string topic, Action<T> handler);

	void Unsubscribe<T>(string topic, Action<T> handler);

	void Publish<T>(string topic, T data);
}
