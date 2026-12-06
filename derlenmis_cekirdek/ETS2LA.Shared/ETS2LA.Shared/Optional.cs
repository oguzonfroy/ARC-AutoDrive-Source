namespace ETS2LA.Shared;

public readonly struct Optional<T>
{
	public T Value { get; }

	public bool HasValue { get; }

	public static Optional<T> Empty => default;

	public Optional(T value)
	{
		Value = value;
		HasValue = true;
	}

	public static implicit operator Optional<T>(T value)
	{
		return new Optional<T>(value);
	}

	public T GetValueOrDefault(T defaultValue = default(T))
	{
		if (!HasValue)
		{
			return defaultValue;
		}
		return Value;
	}

	public override string ToString()
	{
		if (!HasValue)
		{
			return "<Empty>";
		}
		T value = Value;
		return ((value != null) ? value.ToString() : null) ?? "null";
	}
}
