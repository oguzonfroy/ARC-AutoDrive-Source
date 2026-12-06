using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using ETS2LA.Backend.Plugins;
using ETS2LA.Logging;
using ETS2LA.Settings.Global;
using ETS2LA.State;
using ETS2LA.Telemetry;
using ETS2LA.Translations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Localization;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using OrchardCore.Localization;

namespace ETS2LA;

internal static class Utils
{
	public static void HandleFatalException(Exception? ex, TracerProvider? tracerProvider = null, MeterProvider? meterProvider = null)
	{
		if (ex == null)
		{
			return;
		}
		if (ex is AggregateException ex2)
		{
			ex = ex2.Flatten().InnerExceptions.FirstOrDefault() ?? ex;
		}
		string text = "ETS2LA has encountered a fatal error.\n\nError: " + ex.Message + "\n\nStack Trace:\n" + ex.StackTrace;
		try
		{
			if (ex.Message != "ETS2LA is already running")
			{
				AppAnalytics.LogEvent("app.crash", new Dictionary<string, string>
				{
					{
						"exception.type",
						ex.GetType().ToString()
					},
					{ "exception.message", ex.Message },
					{
						"exception.stacktrace",
						ex.StackTrace ?? ""
					}
				});
			}
		}
		catch
		{
		}
		try
		{
			NativeMethods.MessageBox(IntPtr.Zero, text, "ARC APP", 16u);
		}
		catch
		{
		}
		try
		{
			Logger.Error(text, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA\\Utils.cs", 61);
		}
		catch
		{
		}
		LogFileWriter.Current.Save();
		try
		{
			meterProvider?.ForceFlush(5000);
		}
		catch
		{
		}
		try
		{
			tracerProvider?.ForceFlush(5000);
		}
		catch
		{
		}
		Environment.Exit(1);
	}

	public static void HandleContinueClose(string message)
	{
		try
		{
			if (NativeMethods.MessageBox(IntPtr.Zero, message, "ARC APP", 36u) == 6)
			{
				return;
			}
		}
		catch
		{
		}
		Environment.Exit(0);
	}

	public static bool IsRunningAsRoot()
	{
		using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
		return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
	}

	public static bool DoesETS2LAProcessExist()
	{
		return Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName).Length > 1;
	}

	public static string[] WaitForRestartParentProcess(string[] args)
	{
		string text = args.FirstOrDefault((string argument) => argument.StartsWith("--restart-parent-process-id=", StringComparison.Ordinal));
		if (text == null)
		{
			return args;
		}
		if (int.TryParse(text.Substring("--restart-parent-process-id=".Length), out var result) && result != Environment.ProcessId)
		{
			try
			{
				using Process process = Process.GetProcessById(result);
				process.WaitForExit(10000);
			}
			catch (ArgumentException)
			{
			}
			catch (InvalidOperationException)
			{
			}
		}
		DateTime dateTime = DateTime.UtcNow + TimeSpan.FromSeconds(10L);
		while (DoesETS2LAProcessExist() && DateTime.UtcNow < dateTime)
		{
			Thread.Sleep(50);
		}
		return args.Where((string argument) => !argument.StartsWith("--restart-parent-process-id=", StringComparison.Ordinal)).ToArray();
	}

	public static void InitializeTranslations()
	{
		ServiceCollection services = new ServiceCollection();
		List<InstalledPlugin> installedPlugins = InstalledPluginManifest.Current.InstalledPlugins;
		IHostEnvironment implementationInstance = new HostingEnvironment
		{
			ContentRootPath = AppContext.BaseDirectory,
			ContentRootFileProvider = new PhysicalFileProvider(AppContext.BaseDirectory),
			EnvironmentName = Environments.Production,
			ApplicationName = "ETS2LA"
		};
		services.AddSingleton(implementationInstance);
		services.AddLogging();
		services.AddMemoryCache();
		services.AddPortableObjectLocalization((LocalizationOptions options) =>
		{
			options.ResourcesPath = "Localization";
		});
		IEnumerable<string> pluginPaths = from p in installedPlugins.Select((InstalledPlugin p) =>
			{
				InstalledPlugin installedPlugin = p;
				return Path.GetDirectoryName(installedPlugin.DllPath);
			})
			where p != null
			select (p);
		((IServiceCollection)services).AddSingleton((ILocalizationFileLocationProvider)new MultiPoFileProvider(pluginPaths));
		T.Initialize(services.BuildServiceProvider());
		Language displayLanguage = StateSettingsHandler.Current.GetSettings().DisplayLanguage;
		string text = (string.IsNullOrWhiteSpace(displayLanguage?.Code) ? "en" : displayLanguage.Code);
		Logger.Info("Setting application culture to: " + text, "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA\\Utils.cs", 182);
		CultureInfo.CurrentUICulture = (CultureInfo.CurrentCulture = new CultureInfo(text));
		UserSettings.Current.DisplayLanguage = text;
	}
}
