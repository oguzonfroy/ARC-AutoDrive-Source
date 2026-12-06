using System;
using System.CodeDom.Compiler;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using Sprache;
using TruckLib;
using TruckLib.HashFs;
using TruckLib.Sii;

namespace Extractor.Deep;

internal class SiiPathFinder
{
	private static readonly FrozenSet<string> ignorableUnitKeys = new HashSet<string>
	{
		"package_version", "compatible_versions", "suitable_for", "conflict_with", "truck_y_override", "name", "names", "category", "sign_name", "display_name",
		"ferry_name", "static_lod_name", "board_name", "sign_template_names", "editor_name", "default_name", "stamp_name", "city_name", "city_name_localized", "short_city_name",
		"truck_lp_template", "variation", "vegetation", "overlay", "no_stretch_start", "no_stretch_end", "vehicle_brands", "acc_list", "trailer_chains", "info",
		"map_title", "map_desc", "intro_cutscene_tag", "start_position_tag", "condition_data", "str_params", "color_variant", "allowed_vehicle", "overlay_schemes"
	}.ToFrozenSet();

	private static readonly FrozenSet<string> ignorableUnitClasses = new HashSet<string>
	{
		"cargo_def", "traffic_spawn_condition", "traffic_rule_data", "mail_text", "driver_names", "localization_db", "input_device_config", "default_input_config", "default_input_entry", "default_setup_entry",
		"academy_scenario_goal"
	}.ToFrozenSet();

	[GeneratedRegex("(?:src|face)=(\\S*)")]
	[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.2326")]
	private static Regex uiHtmlPathRegex()
	{
		return _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__uiHtmlPathRegex_1.Instance;
	}

	public static (PotentialPaths Paths, HashSet<string> ConsumedSuis) FindPathsInSii(byte[] fileBuffer, string filePath, IFileSystem fs)
	{
		string text = Encoding.UTF8.GetString(fileBuffer[0..4]);
		switch (text)
		{
		default:
			if (!text.StartsWith("3nK"))
			{
				return (Paths: new PotentialPaths(), ConsumedSuis: new HashSet<string>());
			}
			break;
		case "SiiN":
		case "\ufeffS":
		case "ScsC":
			break;
		}
		string parent = PathUtils.GetParent(filePath);
		try
		{
			SiiFile siiFile = SiiFile.Load(fileBuffer, parent, fs, ignoreMissingIncludes: true);
			PotentialPaths item = FindPathsInSii(siiFile, fs);
			HashSet<string> item2 = siiFile.Includes.ToHashSet();
			return (Paths: item, ConsumedSuis: item2);
		}
		catch (ParseException)
		{
			if (!filePath.StartsWith("/ui/template"))
			{
				Debugger.Break();
			}
			throw;
		}
		catch (Exception)
		{
			Debugger.Break();
			throw;
		}
	}

	public static (PotentialPaths Paths, HashSet<string> ConsumedSuis) FindPathsInSii(string siiStr, string filePath, IFileSystem fs)
	{
		string parent = PathUtils.GetParent(filePath);
		try
		{
			SiiFile siiFile = SiiFile.Load(siiStr, parent, fs, ignoreMissingIncludes: true);
			PotentialPaths item = FindPathsInSii(siiFile, fs);
			HashSet<string> item2 = siiFile.Includes.ToHashSet();
			return (Paths: item, ConsumedSuis: item2);
		}
		catch (Exception)
		{
			Debugger.Break();
			throw;
		}
	}

	private static PotentialPaths FindPathsInSii(SiiFile sii, IFileSystem fs)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (string include in sii.Includes)
		{
			if (include.StartsWith('/'))
			{
				potentialPaths.Add(include);
			}
			else
			{
				potentialPaths.Add("/" + include);
			}
		}
		foreach (Unit unit in sii.Units)
		{
			if (unit.Class == "company_permanent")
			{
				string text = unit.Name.Split('.')[^1];
				potentialPaths.Add("/material/ui/company/small/" + text + ".mat", null);
			}
			else if (unit.Class == "country_data")
			{
				string text2 = unit.Name.Split('.')[^1];
				potentialPaths.Add("/font/license_plate/" + text2 + ".font", null);
				ConstructLicensePlateMatPaths(text2, potentialPaths, fs);
			}
			else if (unit.Class == "mod_package")
			{
				ConstructLocalizedModDescriptionPaths(unit, potentialPaths);
			}
			foreach (KeyValuePair<string, object> attribute in unit.Attributes)
			{
				ProcessSiiUnitAttribute(unit.Class, attribute, potentialPaths);
			}
		}
		return potentialPaths;
	}

	private static void ConstructLocalizedModDescriptionPaths(Unit unit, PotentialPaths potentialPaths)
	{
		if (unit.Attributes.TryGetValue("description_file", out var value))
		{
			string[] array = new string[43]
			{
				"bg_bg", "ca_es", "cs_cz", "da_dk", "de_de", "el_gr", "en_gb", "en_us", "es_es", "es_la",
				"et_ee", "eu_es", "fi_fi", "fr_ca", "fr_fr", "gl_es", "hr_hr", "hu_hu", "it_it", "ja_jp",
				"ka_ge", "ko_kr", "lt_lt", "lv_lv", "mk_mk", "nl_nl", "no_no", "pl_pl", "pl_si", "pt_br",
				"pt_pt", "ro_ro", "ru_ru", "sk_sk", "sl_sl", "sr_sp", "sr_sr", "sv_se", "tr_tr", "uk_uk",
				"vi_vn", "zh_cn", "zh_tw"
			};
			foreach (string text in array)
			{
				potentialPaths.Add(PathUtils.AppendBeforeExtension(value, "." + text));
			}
		}
	}

	private static void ConstructLicensePlateMatPaths(string country, PotentialPaths potentialPaths, IFileSystem fs)
	{
		potentialPaths.Add("/material/ui/lp/" + country + "/trailer.mat", null);
		string path = "/def/country/" + country + "/license_plates.sii";
		if (!fs.FileExists(path))
		{
			return;
		}
		try
		{
			SiiFile licensePlates = SiiFile.Open(path, fs);
			ConstructLicensePlateMatPaths(country, potentialPaths, licensePlates);
		}
		catch
		{
			Debugger.Break();
		}
	}

	internal static void ConstructLicensePlateMatPaths(string country, PotentialPaths potentialPaths, SiiFile licensePlates)
	{
		potentialPaths.Add("/material/ui/lp/" + country + "/trailer.mat");
		potentialPaths.Add("/material/ui/lp/" + country + "/truck_front.mat");
		potentialPaths.Add("/material/ui/lp/" + country + "/truck_rear.mat");
		potentialPaths.Add("/material/ui/lp/" + country + "/police_front.mat");
		potentialPaths.Add("/material/ui/lp/" + country + "/police_rear.mat");
		foreach (Unit unit in licensePlates.Units)
		{
			if (unit.Attributes.TryGetValue("type", out var value) && !((value == "trailer") ? true : false))
			{
				object arg = ((value == "car") ? "" : (value + "_"));
				if (unit.Attributes.TryGetValue("background_front", out object value2))
				{
					potentialPaths.Add($"/material/ui/lp/{country}/{value2}.mat", null);
				}
				else
				{
					potentialPaths.Add($"/material/ui/lp/{country}/{arg}front.mat", null);
				}
				if (unit.Attributes.TryGetValue("background_rear", out object value3))
				{
					potentialPaths.Add($"/material/ui/lp/{country}/{value3}.mat", null);
				}
				else
				{
					potentialPaths.Add($"/material/ui/lp/{country}/{arg}rear.mat", null);
				}
			}
		}
	}

	internal static void ProcessSiiUnitAttribute(string unitClass, KeyValuePair<string, dynamic> attrib, PotentialPaths potentialPaths)
	{
		if (!ignorableUnitClasses.Contains(unitClass) && !ignorableUnitKeys.Contains(attrib.Key))
		{
			if (attrib.Value is string)
			{
				ProcessStringAttribute(attrib, unitClass, potentialPaths);
			}
			else if (attrib.Value is IList<object> && attrib.Value[0] is string)
			{
				ProcessArrayAttribute(attrib, unitClass, potentialPaths);
			}
		}
	}

	private static void ProcessArrayAttribute(KeyValuePair<string, dynamic> attrib, string unitClass, PotentialPaths potentialPaths)
	{
		IEnumerable<string> enumerable = ((IList<object>)attrib.Value).Where((dynamic x) => x is string).Cast<string>();
		if (unitClass == "license_plate_data" || unitClass == "city_data")
		{
			if (!attrib.Key.Contains("def"))
			{
				return;
			}
			{
				foreach (string item in enumerable)
				{
					foreach (Match item2 in uiHtmlPathRegex().Matches(item))
					{
						potentialPaths.Add(item2.Groups[1].Value, null);
					}
				}
				return;
			}
		}
		foreach (string item3 in enumerable)
		{
			string key = attrib.Key;
			switch (key)
			{
			case "sounds":
			case "sound_path":
				potentialPaths.Add(GetSoundPath(item3), null);
				continue;
			case "adr_info_icon":
			case "fallback":
			{
				string[] array = item3.Split("|");
				if (array.Length == 2)
				{
					potentialPaths.Add(array[1], null);
				}
				else
				{
					Debugger.Break();
				}
				continue;
			}
			}
			if (unitClass == "company_permanent" && key == "sound")
			{
				string[] array2 = item3.Split("|");
				if (array2.Length == 2)
				{
					potentialPaths.Add(array2[1], null);
				}
				else
				{
					Debugger.Break();
				}
			}
			else if (unitClass == "overlay_def")
			{
				potentialPaths.Add("/material/overlay/" + item3 + ".mat", null);
				if (attrib.Key == "road_names")
				{
					potentialPaths.Add("/material/ui/map/road/road_" + item3 + ".mat", null);
				}
			}
			else
			{
				potentialPaths.Add(item3, null);
			}
		}
	}

	private static string GetSoundPath(string str)
	{
		int num = str.IndexOf('|');
		num = ((num != -1) ? (num + 1) : 0);
		int num2 = str.IndexOf('#');
		if (num2 == -1)
		{
			num2 = str.Length;
		}
		int num3 = num;
		return str.Substring(num3, num2 - num3);
	}

	private static void ProcessStringAttribute(KeyValuePair<string, dynamic> attrib, string unitClass, PotentialPaths potentialPaths)
	{
		string str = attrib.Value;
		string key = attrib.Key;
		switch (unitClass)
		{
		case "sign_template_text":
			if (!(key == "text"))
			{
				goto default;
			}
			goto case "ui::text";
		default:
			if (!(key == "offence_message"))
			{
				if (key == "icon" && unitClass != "mod_package")
				{
					string str2 = $"/material/ui/accessory/{(object?)attrib.Value}.mat";
					potentialPaths.Add(str2, null);
					break;
				}
				switch (key)
				{
				case "sound_path":
				case "sound_sfx":
				case "scene_music":
					potentialPaths.Add(GetSoundPath(str), null);
					break;
				default:
					potentialPaths.Add(str, null);
					break;
				}
				break;
			}
			goto case "ui::text";
		case "ui::text":
		case "ui::text_template":
		case "ui::text_common":
		case "ui_text_bar":
		{
			dynamic val = Regex.Matches(attrib.Value, "(?:src|face)=(\\S*)");
			{
				foreach (object item in val)
				{
					Match match = (Match)(dynamic)item;
					potentialPaths.Add(match.Groups[1].Value, null);
				}
				break;
			}
		}
		}
	}

	public static void FindPathsInUnconsumedSuis(HashSet<string> consumedSuis, HashSet<string> everything, AssetLoader multiModWrapper)
	{
		PotentialPaths other = FindPathsInUnconsumedSuis(everything.Where((string p) => p.EndsWith(".sui")).Except(consumedSuis).ToList(), multiModWrapper);
		everything.UnionWith(other);
	}

	public static PotentialPaths FindPathsInUnconsumedSuis(IEnumerable<string> unconsumedSuis, IFileSystem fs)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (string unconsumedSui in unconsumedSuis)
		{
			if (fs.FileExists(unconsumedSui))
			{
				fs.ReadAllText(unconsumedSui);
				string siiStr = $"SiiNunit \r\n{{\r\n    foo : bar \r\n    {{\r\n@include \"{unconsumedSui}\"\r\n    }}\r\n}}";
				try
				{
					PotentialPaths item = FindPathsInSii(siiStr, unconsumedSui, fs).Paths;
					potentialPaths.UnionWith(item.Except(new _003C_003Ez__ReadOnlySingleElementList<string>(unconsumedSui)));
				}
				catch (Exception)
				{
				}
			}
		}
		return potentialPaths;
	}
}
