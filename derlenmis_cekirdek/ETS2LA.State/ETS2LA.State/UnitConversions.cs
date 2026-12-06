using System;
using ETS2LA.Translations;

namespace ETS2LA.State;

public static class UnitConversions
{
	public static float ToScientificUnits(UnitType type, float value, Units fromUnits)
	{
		switch (type)
		{
		case UnitType.Speed:
			switch (fromUnits)
			{
			case Units.Metric:
				return value / 3.6f;
			case Units.Imperial:
				return value * 0.44704f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Distance:
			switch (fromUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value * 0.3048f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Liquid:
			switch (fromUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value * 4.54609f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Weight:
			switch (fromUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value * 0.453592f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Temperature:
			switch (fromUnits)
			{
			case Units.Metric:
				return value + 273.15f;
			case Units.Imperial:
				return (value - 32f) * 5f / 9f + 273.15f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Pressure:
			switch (fromUnits)
			{
			case Units.Metric:
				return value * 100f;
			case Units.Imperial:
				return value * 6894.76f;
			case Units.Scientific:
				return value;
			}
			break;
		}
		throw new NotImplementedException($"Conversion for {type} from {fromUnits} is not implemented.");
	}

	public static float FromScientificUnits(UnitType type, float value, Units toUnits)
	{
		switch (type)
		{
		case UnitType.Speed:
			switch (toUnits)
			{
			case Units.Metric:
				return value * 3.6f;
			case Units.Imperial:
				return value / 0.44704f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Distance:
			switch (toUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value / 0.3048f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Liquid:
			switch (toUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value / 4.54609f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Weight:
			switch (toUnits)
			{
			case Units.Metric:
				return value;
			case Units.Imperial:
				return value / 0.453592f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Temperature:
			switch (toUnits)
			{
			case Units.Metric:
				return value - 273.15f;
			case Units.Imperial:
				return (value - 273.15f) * 9f / 5f + 32f;
			case Units.Scientific:
				return value;
			}
			break;
		case UnitType.Pressure:
			switch (toUnits)
			{
			case Units.Metric:
				return value / 100f;
			case Units.Imperial:
				return value / 6894.76f;
			case Units.Scientific:
				return value;
			}
			break;
		}
		throw new NotImplementedException($"Conversion for {type} to {toUnits} is not implemented.");
	}

	public static string GetUnitName(UnitType type, Units units)
	{
		switch (type)
		{
		case UnitType.Speed:
			switch (units)
			{
			case Units.Metric:
				return T._("kilometers per hour");
			case Units.Imperial:
				return T._("miles per hour");
			case Units.Scientific:
				return T._("meters per second");
			}
			break;
		case UnitType.Distance:
			switch (units)
			{
			case Units.Metric:
				return T._("meters");
			case Units.Imperial:
				return T._("feet");
			case Units.Scientific:
				return T._("meters");
			}
			break;
		case UnitType.Liquid:
			switch (units)
			{
			case Units.Metric:
				return T._("liters");
			case Units.Imperial:
				return T._("gallons");
			case Units.Scientific:
				return T._("liters");
			}
			break;
		case UnitType.Weight:
			switch (units)
			{
			case Units.Metric:
				return T._("kilograms");
			case Units.Imperial:
				return T._("pounds");
			case Units.Scientific:
				return T._("kilograms");
			}
			break;
		case UnitType.Temperature:
			switch (units)
			{
			case Units.Metric:
				return T._("°C");
			case Units.Imperial:
				return T._("°F");
			case Units.Scientific:
				return T._("K");
			}
			break;
		case UnitType.Pressure:
			switch (units)
			{
			case Units.Metric:
				return T._("bar");
			case Units.Imperial:
				return T._("psi");
			case Units.Scientific:
				return T._("Pascals");
			}
			break;
		}
		throw new NotImplementedException($"Unit name for {type} in {units} is not implemented.");
	}

	public static string GetUnitAbbreviation(UnitType type, Units units)
	{
		switch (type)
		{
		case UnitType.Speed:
			switch (units)
			{
			case Units.Metric:
				return T._("km/h");
			case Units.Imperial:
				return T._("mph");
			case Units.Scientific:
				return T._("m/s");
			}
			break;
		case UnitType.Distance:
			switch (units)
			{
			case Units.Metric:
				return T._("m");
			case Units.Imperial:
				return T._("ft");
			case Units.Scientific:
				return T._("m");
			}
			break;
		case UnitType.Liquid:
			switch (units)
			{
			case Units.Metric:
				return T._("L");
			case Units.Imperial:
				return T._("gal");
			case Units.Scientific:
				return T._("L");
			}
			break;
		case UnitType.Weight:
			switch (units)
			{
			case Units.Metric:
				return T._("kg");
			case Units.Imperial:
				return T._("lbs");
			case Units.Scientific:
				return T._("kg");
			}
			break;
		case UnitType.Temperature:
			switch (units)
			{
			case Units.Metric:
				return T._("°C");
			case Units.Imperial:
				return T._("°F");
			case Units.Scientific:
				return T._("K");
			}
			break;
		case UnitType.Pressure:
			switch (units)
			{
			case Units.Metric:
				return T._("bar");
			case Units.Imperial:
				return T._("psi");
			case Units.Scientific:
				return T._("Pa");
			}
			break;
		}
		throw new NotImplementedException($"Unit abbreviation for {type} in {units} is not implemented.");
	}
}
