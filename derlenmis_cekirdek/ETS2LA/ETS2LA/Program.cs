using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using ETS2LA.Backend;
using ETS2LA.Game;
using ETS2LA.Game.Telemetry;
using ETS2LA.Logging;
using ETS2LA.Networking;
using ETS2LA.Overlay;
using ETS2LA.State;
using ETS2LA.Telemetry;
using ETS2LA.Translations;
using ETS2LA.UI;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Velopack;
using Velopack.Locators;

namespace ETS2LA;

internal static class Program
{
	private static TracerProvider? tracerProvider;

	private static MeterProvider? meterProvider;

	[STAThread]
	private static void Main(string[] args)
	{
		VelopackApp.Build().SetAutoApplyOnStartup(autoApply: false).Run();
		string serviceVersion = VelopackLocator.Current?.CurrentlyInstalledVersion?.ToString() ?? Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "unknown";
		Utils.InitializeTranslations();
		TaskScheduler.UnobservedTaskException += (object? sender, UnobservedTaskExceptionEventArgs e) =>
		{
			e.SetObserved();
			Utils.HandleFatalException(e.Exception, tracerProvider, meterProvider);
		};
		args = Utils.WaitForRestartParentProcess(args);
		if (Utils.IsRunningAsRoot())
		{
			Utils.HandleContinueClose(T._("ETS2LA is running as a system administrator. This puts your system at risk if you use 3rd party plugins. Select Yes to continue anyway and accept the risk."));
		}
		if (Utils.DoesETS2LAProcessExist())
		{
			throw new InvalidOperationException("ARCAPP is already running, please close it from the Task Manager.");
		}
		if (!ArcHub.HubdanAcildi())
		{
			NativeMethods.MessageBox(IntPtr.Zero, "ETS2 Auto Drive yalnız ARC üzerinden açılabilir.\n\nARC'ı aç, lisansını gir ve ARC Hub'dan ETS2 Auto Drive'ı seç.", "ARC ETS2 Auto Drive", 262192u);
			return;
		}
		ResourceBuilder resourceBuilder = ResourceBuilder.CreateDefault().AddService("ETS2LA", null, serviceVersion).AddAttributes(OTelAttributes.GetAttributes());
		tracerProvider = Sdk.CreateTracerProviderBuilder().SetResourceBuilder(resourceBuilder).AddSource("ETS2LA.*")
			.AddOtlpExporter((OtlpExporterOptions options) =>
			{
				options.Protocol = OtlpExportProtocol.HttpProtobuf;
				options.Endpoint = new Uri("http://localhost:4318/v1/traces");
			})
			.Build();
		meterProvider = Sdk.CreateMeterProviderBuilder().SetResourceBuilder(resourceBuilder).AddMeter("ETS2LA.*")
			.AddOtlpExporter((OtlpExporterOptions options) =>
			{
				options.Protocol = OtlpExportProtocol.HttpProtobuf;
				options.Endpoint = new Uri("http://localhost:4318/v1/metrics");
			})
			.Build();
		bool shutdown = false;
		Task.Factory.StartNew(() =>
		{
			while (!shutdown)
			{
				AppAnalytics.Pulse();
				Thread.Sleep(TimeSpan.FromMinutes(1L));
			}
		}, TaskCreationOptions.LongRunning);
		Task.Run(() =>
		{
			_ = OverlayHandler.Current;
			PluginBackend current = PluginBackend.Current;
			_ = GameTelemetry.Current;
			_ = ApplicationState.Current;
			_ = NetworkingClient.Current;
			_ = GameHandler.Current;
			ArcHub.MenuTusunuBagla();
			ArcKisayollar.Bagla();
			ArcOtomatikKurulum.Baslat();
			ArcHub.LisansIzlemeyiBaslat();
			current.Start();
		});
		UserInterface.Start(args);
		shutdown = true;
		PluginBackend.Current.Shutdown();
		OverlayHandler.Current.Shutdown();
		GameTelemetry.Current.Shutdown();
		ApplicationState.Current.Shutdown();
		LogFileWriter.Current.Save();
		meterProvider?.Dispose();
		tracerProvider?.Dispose();
	}
}
