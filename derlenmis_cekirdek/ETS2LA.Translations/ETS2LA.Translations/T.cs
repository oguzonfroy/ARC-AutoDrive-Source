using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace ETS2LA.Translations;

public static class T
{
	private static IStringLocalizer? _localizer;

	private static IServiceProvider? _serviceProvider;

	public const string MARKA = "ARC ETS2 Auto Drive";

	public static void Initialize(IServiceProvider provider)
	{
		_localizer = provider.GetRequiredService<IStringLocalizerFactory>().Create(typeof(T));
		_serviceProvider = provider;
	}

	public static string _(string name, params object[] arguments)
	{
		if (_localizer == null)
		{
			return Marka(string.Format(name, arguments));
		}
		return Marka(_localizer[name, arguments]);
	}

	public static string L(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text ?? string.Empty;
		}
		if (_localizer == null)
		{
			return Marka(text);
		}
		return Marka(_localizer[text].Value);
	}

	private static string Marka(string metin)
	{
		return metin.Replace("ETS2LA", "ARC ETS2 Auto Drive");
	}

	public static string _n(string singular, string plural, int count, params object[] arguments)
	{
		if (_localizer == null)
		{
			return Marka(string.Format((count == 1) ? singular : plural, arguments));
		}
		return Marka(_localizer.Plural(count, singular, plural, arguments.Skip(1).ToArray()));
	}

	public static List<string> LanguageCredits(string languageCode)
	{
		Assembly assembly = typeof(T).Assembly;
		string name = "ETS2LA.Translations.Localization." + languageCode + ".po";
		using Stream stream = assembly.GetManifestResourceStream(name);
		if (stream == null)
		{
			return new List<string> { "No credits available." };
		}
		using StreamReader streamReader = new StreamReader(stream);
		List<string> list = new List<string>();
		while (!streamReader.EndOfStream)
		{
			string text = streamReader.ReadLine();
			if (text == null || !text.StartsWith("#"))
			{
				break;
			}
			string text2 = text.Substring(1).Trim();
			if (!string.IsNullOrEmpty(text2))
			{
				int num = text2.IndexOf('<') - 1;
				int num2 = text2.IndexOf('>');
				if (num >= 0 && num2 > num)
				{
					text2 = text2.Remove(num, num2 - num + 1).Trim();
				}
				list.Add(text2);
			}
		}
		return list;
	}
}
