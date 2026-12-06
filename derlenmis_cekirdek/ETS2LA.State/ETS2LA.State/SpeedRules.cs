using System;

namespace ETS2LA.State;

public static class SpeedRules
{
	public const float Unlimited = 69.44444f;

	public const float MinCruiseSpeed = 11f;

	public static float Cap(float desired, float maximum)
	{
		if (!(maximum > 0f) || !(desired > maximum))
		{
			return desired;
		}
		return maximum;
	}

	public static float NoLimitTarget(float setting, float maximum)
	{
		if (!(setting > 0f))
		{
			if (!(maximum > 0f))
			{
				return 69.44444f;
			}
			return maximum;
		}
		return Cap(setting, maximum);
	}

	public static float Engage(float limitWithOffsets, float truckSpeed, float fallback, float noLimitTarget = 0f, bool unlimitedCard = false)
	{
		if (limitWithOffsets > 0f)
		{
			return limitWithOffsets;
		}
		if (noLimitTarget > 0f && (unlimitedCard || truckSpeed >= 11f))
		{
			return noLimitTarget;
		}
		return MathF.Max(truckSpeed, fallback);
	}

	public static bool NoLimitReady(bool unlimitedCard, long sinceMs, float truckSpeed)
	{
		if (!unlimitedCard)
		{
			if (sinceMs >= 3000)
			{
				return truckSpeed >= 11f;
			}
			return false;
		}
		return true;
	}

	public static float OnNewLimit(float newLimit, float desired, float lastLimit, bool lastWasNoLimit, float maximum)
	{
		float num = ((lastLimit != 0f && !lastWasNoLimit) ? (desired - lastLimit) : 0f);
		bool flag = maximum <= 1f || lastLimit < maximum;
		return MathF.Max(newLimit + (flag ? num : 0f), newLimit * 0.5f);
	}

	public static float Yield(float desired, float yieldCap)
	{
		if (!(yieldCap > 0f) || !(yieldCap < desired))
		{
			return desired;
		}
		return yieldCap;
	}
}
