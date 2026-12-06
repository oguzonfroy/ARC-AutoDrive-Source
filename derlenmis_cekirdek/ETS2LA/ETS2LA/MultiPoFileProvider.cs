using System;
using System.Collections.Generic;
using System.IO;
using ETS2LA.Logging;
using Microsoft.Extensions.FileProviders;
using OrchardCore.Localization;

namespace ETS2LA;

public class MultiPoFileProvider : ILocalizationFileLocationProvider
{
	private readonly List<IFileProvider> _fileProviders;

	public MultiPoFileProvider(IEnumerable<string> pluginPaths)
	{
		_fileProviders = new List<IFileProvider>
		{
			new PhysicalFileProvider(AppContext.BaseDirectory)
		};
		foreach (string pluginPath in pluginPaths)
		{
			if (Directory.Exists(pluginPath))
			{
				string path = (pluginPath.EndsWith("\\") ? pluginPath : (pluginPath + "\\"));
				path = Path.Combine(AppContext.BaseDirectory, path);
				Logger.Info("Added Localization provider " + path, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA\\Utils.cs", 222);
				_fileProviders.Add(new PhysicalFileProvider(path));
			}
		}
	}

	public IEnumerable<IFileInfo> GetLocations(string cultureName)
	{
		List<IFileInfo> list = new List<IFileInfo>();
		foreach (IFileProvider fileProvider in _fileProviders)
		{
			IFileInfo fileInfo = fileProvider.GetFileInfo(Path.Combine("Localization", cultureName + ".po"));
			Logger.Info("Checking for localization file: " + fileInfo.PhysicalPath, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA\\Utils.cs", 235);
			if (fileInfo.Exists)
			{
				list.Add(fileInfo);
			}
		}
		return list;
	}
}
