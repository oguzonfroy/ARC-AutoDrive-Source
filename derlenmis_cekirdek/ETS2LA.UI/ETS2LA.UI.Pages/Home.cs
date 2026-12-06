using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ARC.Arac;
using ETS2LA.Backend;
using ETS2LA.Game.Telemetry;
using ETS2LA.Logging;
using ETS2LA.Networking;
using ETS2LA.Networking.News;
using ETS2LA.Overlay;
using ETS2LA.Settings.Global;
using ETS2LA.Shared;
using ETS2LA.State;
using ETS2LA.Translations;
using ETS2LA.UI.Shared.Components;
using Markdig;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace ETS2LA.UI.Pages;

[Route("/")]
public class Home : ComponentBase, IDisposable
{
	private class ArticleWrapper
	{
		public string RenderedTitle;

		public string RenderedContentSummary;

		public string RenderedContent;

		public Article Article { get; set; }

		public bool IsExpanded { get; set; }

		public string TranslatedTitle { get; set; } = string.Empty;

		public string TranslatedContentSummary { get; set; } = string.Empty;

		public string TranslatedContent { get; set; } = string.Empty;
	}

	private List<string> Sponsors = new List<string> { "AkhtiveLzz", "Lun011666", "luuukske", "McAs13", "Private Sponsor", "Private Sponsor" };

	private bool alreadyChecked;

	private bool sponsorBadgeLoaded;

	private bool sponsorBadgeFailed;

	private bool NewsSettingsDialogOpen;

	private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

	private List<ArticleWrapper> ArticleWrappers = new List<ArticleWrapper>();

	private List<(string Title, bool Open)> OverlayWindows = new List<(string, bool)>();

	private Timer? overlayTimer;

	private static readonly (string Renk, string Ad)[] OkRenkleri = new (string, string)[8]
	{
		("#FFFFFF", "Beyaz"),
		("#2DD4BF", "Turkuaz"),
		("#8B5CF6", "Mor"),
		("#22C55E", "Yeşil"),
		("#FACC15", "Sarı"),
		("#FB923C", "Turuncu"),
		("#EF4444", "Kırmızı"),
		("#3B82F6", "Mavi")
	};

	private static readonly (string Id, string Ad, string Aciklama)[] EklentiOzellikleri = new (string, string, string)[3]
	{
		("tumppi066.internalvisualization", "ARC Vision", "Yolu, şeritleri ve tırın konumunu canlı gösterir. Otonom sürüşten bağımsızdır"),
		("arc.discord", "Discord durumu", "Discord profilinde ARC ile sürdüğünü ve hızını gösterir"),
		("zkhan4509.realforcefeedback", "Direksiyon dönüşü", "Otopilot dönerken direksiyon setin de döner, güç geri bildirimi verir")
	};

	private bool hedefUyariAcik;

	private Timer? telemetriTimer;

	private string telemetriImza = "";

	private bool tanitimAcik = !WindowSettings.Current.ArcIntroSeen;

	private int tanitimAdim;

	private static readonly (DrivingMode Mode, string Name, string Info)[] DrivingModes = new (DrivingMode, string, string)[3]
	{
		(DrivingMode.FullSelfDriving, "Tam otomatik sürüş", "Direksiyon ve hız birlikte"),
		(DrivingMode.LaneAssistOnly, "Yalnız şerit takibi", "Direksiyon ARC'de, gaz ve fren sende"),
		(DrivingMode.AdaptiveCruiseControlOnly, "Yalnız adaptif hız", "Gaz ve fren ARC'de, direksiyon sende")
	};

	private string logKopyaDurum = "";

	private bool logKopyalaniyor;

	private string? dkCekmece;

	private const string DkTir = "<path d='M2 7h12v9H2zM14 10h4l3 3v3h-7z'/><circle cx='6' cy='17.5' r='1.7'/><circle cx='17' cy='17.5' r='1.7'/>";

	private const string DkOtobus = "<rect x='4' y='3' width='16' height='14' rx='2.5'/><path d='M4 10h16M7.5 17v2.5M16.5 17v2.5'/>";

	private const string DkDisli = "<circle cx='12' cy='12' r='3'/><path d='M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z'/>";

	private const string TestNotu = "TEST aşamasında, her durumda doğru çalışmayabilir; direksiyonun başında ol. ";

	private const string DkStil = "<style>.dk-ust{display:flex;align-items:center;gap:16px;margin-bottom:20px}.dk-ust h3{margin:0;font-size:17px;font-weight:650;color:#fff}.dk-arac-durum{margin-left:auto;font-size:12px;color:#9b93b7}.dk-arac{display:flex;gap:4px;padding:4px;border-radius:99px;background:#0c0a12;border:1px solid rgba(167,139,250,.13)}.dk-arac button{display:flex;align-items:center;gap:8px;padding:8px 16px;border:0;border-radius:99px;background:transparent;color:#9b93b7;font-size:13px;font-weight:650;cursor:pointer}.dk-arac button svg{width:16px;height:16px}.dk-arac button.dk-secili{background:#8b5cf6;color:#fff;padding:8px 16px}.dk-dock{display:flex;flex-wrap:wrap;gap:14px}.dk-kume{display:flex;flex-direction:column;gap:12px}.dk-kume>b{padding-left:4px;font-size:11px;font-weight:700;letter-spacing:.14em;text-transform:uppercase;color:#6f6889}.dk-dugmeler{display:flex;gap:6px;padding:16px 12px 12px;border-radius:20px;background:rgba(12,10,18,.55);border:1px solid rgba(167,139,250,.12)}.dk-d{position:relative;width:80px;display:flex;flex-direction:column;align-items:center;gap:9px;text-align:center}.dk-yuv{width:62px;height:62px;border-radius:50%;display:grid;place-items:center;border:1px solid rgba(167,139,250,.12);background:#251f36;color:#9b93b7;cursor:pointer;transition:transform .15s,box-shadow .2s,background .2s}.dk-yuv svg{width:24px;height:24px}.dk-yuv:hover{transform:translateY(-2px)}.dk-yuv:focus-visible,.dk-rozet:focus-visible,.dk-arac button:focus-visible,.dk-kenar:focus-visible{outline:2px solid #c4b5fd;outline-offset:3px}.dk-d.a .dk-yuv{background:radial-gradient(circle at 35% 30%,#a78bfa,#7c3aed 70%);color:#fff;border-color:transparent;box-shadow:0 0 0 4px rgba(139,92,246,.18),0 10px 24px -8px rgba(139,92,246,.9)}.dk-d.acilan .dk-yuv{outline:2px solid #fff;outline-offset:4px}.dk-ad{min-height:30px;font-size:12px;font-weight:600;line-height:1.25;color:#9b93b7}.dk-d.a .dk-ad{color:#f3f0ff}.dk-rozet{position:absolute;top:-4px;right:6px;z-index:2;width:24px;height:24px;border-radius:50%;display:grid;place-items:center;padding:0;background:#1c1729;border:1px solid rgba(167,139,250,.32);color:#a78bfa;cursor:pointer}.dk-rozet svg{width:14px;height:14px}.dk-d.acilan .dk-rozet{background:#8b5cf6;color:#fff;border-color:transparent}.dk-cekmece{margin-top:20px;padding:18px 22px;border-radius:18px;background:#1c1729;border:1px solid rgba(167,139,250,.28);display:flex;align-items:center;flex-wrap:wrap;gap:28px}.dk-c-bas{display:flex;align-items:center;gap:14px;padding-right:24px;border-right:1px solid rgba(167,139,250,.12);min-width:280px;max-width:360px;position:relative}.dk-c-ik{flex:none;width:46px;height:46px;border-radius:50%;display:grid;place-items:center;background:radial-gradient(circle at 35% 30%,#a78bfa,#7c3aed 70%);color:#fff}.dk-c-ik svg{width:22px;height:22px}.dk-c-bas h4{margin:0;font-size:15px;font-weight:700;color:#fff}.dk-c-bas p{margin:3px 0 0;font-size:12px;line-height:1.4;color:#9b93b7}.dk-kapat{position:absolute;top:-6px;right:6px;width:22px;height:22px;border:0;border-radius:50%;background:transparent;color:#6f6889;font-size:18px;line-height:1;cursor:pointer}.dk-kapat:hover{color:#fff}.dk-kay{flex:1;min-width:280px;display:grid;grid-template-columns:auto 1fr auto;align-items:center;gap:14px;cursor:pointer}.dk-renk{width:30px;height:30px;border-radius:50%}.dk-kay-orta small{display:block;margin-bottom:8px;font-size:12px;color:#9b93b7}.dk-kay input{-webkit-appearance:none;appearance:none;width:100%;height:8px;margin:0;border-radius:99px;background:linear-gradient(90deg,var(--iz) var(--p),#251f36 var(--p));cursor:pointer}.dk-kay input::-webkit-slider-thumb{-webkit-appearance:none;width:22px;height:22px;border-radius:50%;background:#fff;box-shadow:0 2px 10px rgba(0,0,0,.5)}.dk-kay input:focus-visible{outline:2px solid #c4b5fd;outline-offset:6px}.dk-kay em{min-width:50px;font-style:normal;font-size:15px;font-weight:700;text-align:right;color:#fff}.dk-kenarlar{flex:1;display:grid;grid-template-columns:repeat(4,minmax(120px,1fr));gap:12px}.dk-kenar{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;border:1px solid rgba(167,139,250,.13);background:#15111f;color:#f3f0ff;text-align:left;cursor:pointer}.dk-kenar.dk-secili{border-color:#8b5cf6;background:rgba(139,92,246,.14)}.dk-kenar b{display:block;font-size:14px}.dk-kenar small{display:block;margin-top:2px;font-size:12px;color:#9b93b7}.dk-mini{flex:none;position:relative;width:44px;height:28px;border-radius:5px;border:1.5px solid #9b93b7}.dk-mini i{position:absolute;border-radius:2px;background:#9b93b7}.dk-kenar.dk-secili .dk-mini{border-color:#a78bfa}.dk-kenar.dk-secili .dk-mini i{background:#a78bfa}.dk-bilgi{flex:1;display:flex;flex-wrap:wrap;gap:12px 28px;font-size:13px;line-height:1.45;color:#d8d2ec}.dk-bilgi span{flex:1;min-width:240px}.dk-bilgi b{display:block;margin-bottom:2px;font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:#a78bfa}.dk-ipucu{margin:14px 0 0;font-size:12px;text-align:center;color:#6f6889}.dk-test{position:absolute;top:-4px;left:4px;z-index:2;padding:2px 5px;border-radius:6px;font-size:9px;font-weight:800;line-height:1.2;letter-spacing:.08em;background:#2b2210;color:#fbbf24;border:1px solid rgba(251,191,36,.45);cursor:help}.dk-ipucu-test{margin:6px 0 0;font-size:12px;text-align:center;color:#c9a54a}.dk-test-ic{display:inline-block;margin-right:4px;padding:1px 5px;border-radius:5px;font-size:9px;font-weight:800;letter-spacing:.08em;background:#2b2210;color:#fbbf24;border:1px solid rgba(251,191,36,.45);vertical-align:1px}.dk-disli{color:#a78bfa}</style>";

	private bool UserExpiredDialogueOpen => NetworkingClient.Current.TokenExpired;

	private bool UnlimitedSpeed
	{
		get
		{
			if (AssistanceSettings.Current.MaximumSpeed <= 0f)
			{
				return !AssistanceSettings.Current.EnabledTrafficRules.Contains(TrafficRule.Speedlimits);
			}
			return false;
		}
	}

	private static GameTelemetryData Tele => GameTelemetry.Current.GetCurrentData();

	private static bool OyunBagli
	{
		get
		{
			if (ApplicationState.Current.IsGameRunning)
			{
				return Tele.sdkActive;
			}
			return false;
		}
	}

	private static bool Metrik => ApplicationState.Current.DisplayUnits != Units.Imperial;

	private static string HizBirim
	{
		get
		{
			if (!Metrik)
			{
				return "MPH";
			}
			return "KM/H";
		}
	}

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	private async Task LogKopyala()
	{
		if (logKopyalaniyor || logKopyaDurum != "")
		{
			return;
		}
		logKopyalaniyor = true;
		try
		{
			string text = await Task.Run(() => ArcLogKopya.Hazirla(LogFileWriter.Current.ReadRecent(), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName, DateTime.Now));
			logKopyaDurum = ((await JSRuntimeExtensions.InvokeAsync<bool>(JS, "copyToClipboard", new object[1] { text })) ? "Kopyalandı, Discord'a yapıştır" : "Kopyalanamadı");
		}
		catch (Exception)
		{
			logKopyaDurum = "Kopyalanamadı";
		}
		logKopyalaniyor = false;
		StateHasChanged();
		await Task.Delay(2500);
		logKopyaDurum = "";
		StateHasChanged();
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.OpenElement(9000, "div");
		__builder.AddAttribute(9001, "style", "display:flex;justify-content:flex-end;margin:0 0 8px 0");
		__builder.OpenElement(9002, "button");
		__builder.AddAttribute(9003, "type", "button");
		__builder.AddAttribute(9004, "title", "Auto Drive logunu panoya kopyalar; destek için Discord'a yapıştır");
		__builder.AddAttribute(9005, "style", "display:inline-flex;align-items:center;gap:6px;padding:6px 12px;border-radius:8px;border:1px solid rgba(167,139,250,.35);background:rgba(109,40,217,.18);color:#e9e3ff;font-size:12px;font-weight:600;cursor:pointer");
		__builder.AddAttribute(9006, "disabled", logKopyalaniyor);
		__builder.AddAttribute(9007, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LogKopyala));
		__builder.AddMarkupContent(9008, "<svg width=\"14\" height=\"14\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\"><rect x=\"9\" y=\"9\" width=\"13\" height=\"13\" rx=\"2\"></rect><path d=\"M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1\"></path></svg>");
		RenderTreeBuilder renderTreeBuilder = __builder;
		string textContent;
		if (logKopyalaniyor)
		{
			textContent = "Kopyalanıyor...";
		}
		else
		{
			textContent = ((logKopyaDurum != "") ? logKopyaDurum : "Log kopyala");
		}
		renderTreeBuilder.AddContent(9009, textContent);
		__builder.CloseElement();
		__builder.CloseElement();
		GameTelemetryData tele = Tele;
		bool oyunBagli = OyunBagli;
		bool enableAssists = ApplicationState.Current.EnableAssists;
		float num = (oyunBagli ? HizCevir(Math.Abs(tele.truckFloat.speed)) : 0f);
		float num2 = (oyunBagli ? HizCevir(tele.truckFloat.speedLimit) : 0f);
		float num3 = HizCevir(ApplicationState.Current.DesiredSpeed);
		float num4 = (Metrik ? 140 : 90);
		float num5 = 471.24f * Math.Clamp(num / num4, 0f, 1f);
		float num6 = 135f + 270f * Math.Clamp(num3 / num4, 0f, 1f);
		bool flag = num2 > 0f && num > num2 + 2f;
		(DrivingMode, string, string) tuple = DrivingModes.First(((DrivingMode Mode, string Name, string Info) tuple10) => tuple10.Mode == ApplicationState.Current.DrivingMode);
		__builder.OpenElement(1, "div");
		__builder.AddAttribute(2, "class", "kp-pano");
		bool flag2 = oyunBagli && tele.truckFloat.routeDistance > 1f;
		float num7 = tele.truckFloat.routeDistance / (Metrik ? 1000f : 1609.34f);
		StateSettings settings = StateSettingsHandler.Current.GetSettings();
		DrivingMode drivingMode = ApplicationState.Current.DrivingMode;
		bool flag3 = enableAssists && drivingMode != DrivingMode.AdaptiveCruiseControlOnly;
		bool flag4 = enableAssists && drivingMode != DrivingMode.LaneAssistOnly;
		(string, string) tuple2 = (oyunBagli ? ("HAZIR", "") : ("BEKLİYOR", "uyari"));
		(string, string, string, string, string)[] array = new (string, string, string, string, string)[6]
		{
			("Oyun bağlantısı", oyunBagli ? "Telemetri geliyor" : "Oyunu aç, SDK'yı etkinleştir", oyunBagli ? "BAĞLI" : "BEKLİYOR", oyunBagli ? "iyi" : "uyari", "<rect x='2' y='6' width='20' height='12' rx='4'/><path d='M7 10v4M5 12h4'/><circle cx='15.5' cy='11' r='1'/><circle cx='18' cy='13.5' r='1'/>"),
			default,
			default,
			default,
			default,
			default
		};
		string text;
		if (flag3)
		{
			text = "Direksiyon ARC'de";
		}
		else
		{
			text = ((drivingMode == DrivingMode.AdaptiveCruiseControlOnly) ? "Bu modda kapalı" : "Sürüş başlayınca devreye girer");
		}
		string text2;
		if (!flag3)
		{
			if (drivingMode != DrivingMode.AdaptiveCruiseControlOnly)
			{
				(text2, _) = tuple2;
			}
			else
			{
				text2 = "KAPALI";
			}
		}
		else
		{
			text2 = "AKTİF";
		}
		ref(string, string, string, string, string) reference = ref array[1];
		string item = text;
		string item2 = text2;
		string item3;
		if (flag3)
		{
			item3 = "iyi";
		}
		else
		{
			item3 = ((drivingMode == DrivingMode.AdaptiveCruiseControlOnly) ? "kapali" : tuple2.Item2);
		}
		reference = ("Şerit takibi", item, item2, item3, "<path d='M6 20L10 4M18 20L14 4M12 5v2M12 10v3M12 16v3'/>");
		object obj;
		if (flag4)
		{
			obj = ((num3 > 0f) ? ("Hedef " + Math.Round(num3) + " " + HizBirim.ToLowerInvariant()) : "Gaz ve fren ARC'de");
		}
		else
		{
			obj = ((drivingMode == DrivingMode.LaneAssistOnly) ? "Bu modda kapalı" : "Sürüş başlayınca devreye girer");
		}
		string text3;
		if (!flag4)
		{
			if (drivingMode != DrivingMode.LaneAssistOnly)
			{
				(text3, _) = tuple2;
			}
			else
			{
				text3 = "KAPALI";
			}
		}
		else
		{
			text3 = "AKTİF";
		}
		ref(string, string, string, string, string) reference2 = ref array[2];
		object item4 = obj;
		string item5 = text3;
		string item6;
		if (flag4)
		{
			item6 = "iyi";
		}
		else
		{
			item6 = ((drivingMode == DrivingMode.LaneAssistOnly) ? "kapali" : tuple2.Item2);
		}
		reference2 = ("Adaptif hız", (string)item4, item5, item6, "<path d='M4 16a8 8 0 1 1 16 0'/><path d='M12 16l5-5'/>");
		ref(string, string, string, string, string) reference3 = ref array[3];
		string item7;
		if (flag2)
		{
			item7 = (string.IsNullOrEmpty(tele.configString.cityDst) ? "GPS rotası açık" : ("→ " + tele.configString.cityDst));
		}
		else
		{
			item7 = "GPS'te rota yok";
		}
		reference3 = ("Rota", item7, flag2 ? "VAR" : "YOK", flag2 ? "iyi" : "kapali", "<path d='M6 20c0-6 12-4 12-10a4 4 0 0 0-8 0'/><circle cx='6' cy='20' r='1.5'/><circle cx='14' cy='10' r='1.5'/>");
		array[4] = ("Otomatik sollama", settings.OvertakeEnabled ? "Boş şeritten geçer, sonra döner" : "Ayarlardan açılabilir", settings.OvertakeEnabled ? "AÇIK" : "KAPALI", settings.OvertakeEnabled ? "iyi" : "kapali", "<path d='M7 17l5-5-5-5M13 17l5-5-5-5'/>");
		array[5] = ("Hedefte dur", ArcSurusAyar.HedefteDur ? ArcSurusAyar.Durum : "Rota sonunda durmaz", ArcSurusAyar.HedefteDur ? "AÇIK" : "KAPALI", ArcSurusAyar.HedefteDur ? "iyi" : "kapali", "<path d='M12 21s7-6.2 7-11a7 7 0 1 0-14 0c0 4.8 7 11 7 11z'/><circle cx='12' cy='10' r='2.5'/>");
		(string, string, string, string, string)[] array2 = array;
		double num8 = Math.Clamp(num / num4, 0f, 1f);
		double num9 = (180.0 + 180.0 * (double)Math.Clamp(num3 / num4, 0f, 1f)) * Math.PI / 180.0;
		__builder.OpenRegion(9100);
		__builder.OpenElement(1, "div");
		__builder.AddAttribute(2, "class", "kk-kokpit");
		__builder.OpenElement(3, "aside");
		__builder.AddAttribute(4, "class", "kk-sol");
		__builder.AddMarkupContent(5, "<span class=\"arc-etiket\">Sistemler</span>");
		(string, string, string, string, string)[] array3 = array2;
		for (int num10 = 0; num10 < array3.Length; num10++)
		{
			(string, string, string, string, string) tuple5 = array3[num10];
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "kk-sis " + tuple5.Item4);
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "kk-ikon");
			__builder.AddContent(10, Ikon(tuple5.Item5));
			__builder.CloseElement();
			__builder.OpenElement(11, "span");
			__builder.AddAttribute(12, "class", "kk-sis-yazi");
			__builder.OpenElement(13, "b");
			__builder.AddContent(14, tuple5.Item1);
			__builder.CloseElement();
			__builder.OpenElement(15, "small");
			__builder.AddContent(16, tuple5.Item2);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(17, "em");
			__builder.AddContent(18, tuple5.Item3);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.OpenElement(20, "section");
		__builder.AddAttribute(21, "class", "kk-orta");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "kk-kadran");
		__builder.AddAttribute(24, "role", "img");
		__builder.AddAttribute(25, "aria-label", "Hız " + Math.Round(num) + " " + HizBirim);
		__builder.OpenElement(26, "svg");
		__builder.AddAttribute(27, "viewBox", "0 0 520 290");
		__builder.AddMarkupContent(28, "<defs><linearGradient id=\"kkHiz\" x1=\"0\" x2=\"1\"><stop offset=\"0\" stop-color=\"#6d28d9\"></stop><stop offset=\"1\" stop-color=\"#c4b5fd\"></stop></linearGradient></defs><path d=\"M60 270 A200 200 0 0 1 460 270\" fill=\"none\" stroke=\"rgba(255,255,255,.07)\" stroke-width=\"18\" stroke-linecap=\"round\"></path>");
		for (int num11 = 0; num11 <= 4; num11++)
		{
			double num12 = (180.0 + 45.0 * (double)num11) * Math.PI / 180.0;
			__builder.OpenElement(29, "line");
			__builder.AddAttribute(30, "x1", F(260.0 + Math.Cos(num12) * 222.0));
			__builder.AddAttribute(31, "y1", F(270.0 + Math.Sin(num12) * 222.0));
			__builder.AddAttribute(32, "x2", F(260.0 + Math.Cos(num12) * 234.0));
			__builder.AddAttribute(33, "y2", F(270.0 + Math.Sin(num12) * 234.0));
			__builder.AddAttribute(34, "class", "kk-cizik");
			__builder.CloseElement();
		}
		if (num8 > 0.002)
		{
			__builder.OpenElement(35, "path");
			__builder.AddAttribute(36, "class", "kk-yay");
			__builder.AddAttribute(37, "d", "M60 270 A200 200 0 0 1 460 270");
			__builder.AddAttribute(38, "pathLength", "100");
			__builder.AddAttribute(39, "fill", "none");
			__builder.AddAttribute(40, "stroke", flag ? "#ef4444" : "url(#kkHiz)");
			__builder.AddAttribute(41, "stroke-width", "18");
			__builder.AddAttribute(42, "stroke-linecap", "round");
			__builder.AddAttribute(43, "stroke-dasharray", F(num8 * 100.0) + " 100");
			__builder.CloseElement();
		}
		if (num3 > 0f)
		{
			__builder.OpenElement(44, "circle");
			__builder.AddAttribute(45, "cx", F(260.0 + Math.Cos(num9) * 200.0));
			__builder.AddAttribute(46, "cy", F(270.0 + Math.Sin(num9) * 200.0));
			__builder.AddAttribute(47, "r", "8");
			__builder.AddAttribute(48, "class", "kk-hedef-isaret");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.OpenElement(49, "div");
		__builder.AddAttribute(50, "class", "kk-hedef");
		__builder.AddMarkupContent(51, "<span>HEDEF</span>");
		__builder.OpenElement(52, "b");
		__builder.AddContent(53, (num3 > 0f) ? Math.Round(num3).ToString() : "–");
		__builder.CloseElement();
		__builder.CloseElement();
		if (num2 > 0f)
		{
			__builder.OpenElement(54, "div");
			__builder.AddAttribute(55, "class", "kk-sinir");
			__builder.AddAttribute(56, "title", "Hız sınırı");
			__builder.AddContent(57, Math.Round(num2));
			__builder.CloseElement();
		}
		__builder.OpenElement(58, "div");
		__builder.AddAttribute(59, "class", "kk-sayi" + (flag ? " asim" : ""));
		__builder.OpenElement(60, "b");
		__builder.AddContent(61, Math.Round(num));
		__builder.CloseElement();
		__builder.OpenElement(62, "small");
		__builder.AddContent(63, HizBirim);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(64, "div");
		__builder.AddAttribute(65, "class", "kk-durum" + (enableAssists ? " aktif" : ""));
		RenderTreeBuilder renderTreeBuilder2 = __builder;
		string textContent2;
		if (enableAssists)
		{
			textContent2 = "OTOPİLOT AKTİF";
		}
		else
		{
			textContent2 = (oyunBagli ? "OTOPİLOT HAZIR" : "OYUN BEKLENİYOR");
		}
		renderTreeBuilder2.AddContent(66, textContent2);
		__builder.CloseElement();
		__builder.OpenElement(67, "div");
		__builder.AddAttribute(68, "class", "kk-durum-alt");
		__builder.AddContent(69, tuple.Item2 + " · " + tuple.Item3);
		__builder.CloseElement();
		__builder.OpenElement(70, "div");
		__builder.AddAttribute(71, "class", "kk-kontrol");
		__builder.OpenElement(72, "div");
		__builder.AddAttribute(73, "class", "kp-mod");
		__builder.AddAttribute(74, "role", "radiogroup");
		__builder.AddAttribute(75, "aria-label", "Sürüş modu");
		(DrivingMode, string, string)[] drivingModes = DrivingModes;
		for (int num13 = 0; num13 < drivingModes.Length; num13++)
		{
			(DrivingMode, string, string) tuple6 = drivingModes[num13];
			DrivingMode secilecek = tuple6.Item1;
			bool flag5 = drivingMode == secilecek;
			__builder.OpenElement(76, "button");
			__builder.AddAttribute(77, "class", flag5 ? "secili" : "");
			__builder.AddAttribute(78, "role", "radio");
			__builder.AddAttribute(79, "aria-checked", flag5);
			__builder.AddAttribute(80, "title", tuple6.Item2 + ": " + tuple6.Item3);
			__builder.AddAttribute(81, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SelectDrivingMode(secilecek);
			}));
			__builder.AddContent(82, secilecek switch
			{
				DrivingMode.FullSelfDriving => "Tam otomatik", 
				DrivingMode.LaneAssistOnly => "Yalnız şerit", 
				_ => "Yalnız hız", 
			});
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.OpenElement(83, "button");
		__builder.AddAttribute(84, "class", "kk-guc kp-ana-dugme" + (enableAssists ? " durdur" : ""));
		__builder.AddAttribute(85, "title", enableAssists ? "Sürüşü durdur" : "Sürüşü başlat");
		__builder.AddAttribute(86, "aria-label", enableAssists ? "Sürüşü durdur" : "Sürüşü başlat");
		__builder.AddAttribute(87, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleAssists));
		__builder.AddMarkupContent(88, "<svg viewBox=\"0 0 24 24\" width=\"34\" height=\"34\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.2\" stroke-linecap=\"round\" aria-hidden=\"true\"><path d=\"M12 3v8\"></path><path d=\"M6.3 6.8a8 8 0 1 0 11.4 0\"></path></svg>");
		__builder.CloseElement();
		__builder.OpenElement(89, "p");
		__builder.AddAttribute(90, "class", "kk-guc-yazi");
		__builder.AddContent(91, enableAssists ? "Durdurmak için bas ya da direksiyona dokun" : "Başlatmak için bas. Kısayol tuşları da çalışır");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(92, "p");
		__builder.AddAttribute(93, "class", "kk-ipucu");
		__builder.AddContent(94, oyunBagli ? ("Vites " + Vites(tele.truckInt.gear) + " · " + Math.Round(tele.truckFloat.engineRpm) + " dev/dk") : "Oyun açılınca vites ve devir burada görünür");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(95, "aside");
		__builder.AddAttribute(96, "class", "kk-sag");
		__builder.AddMarkupContent(97, "<span class=\"arc-etiket\">Rota</span>");
		__builder.OpenElement(98, "div");
		__builder.AddAttribute(99, "class", "kk-mesafe");
		__builder.AddContent(100, flag2 ? num7.ToString((num7 < 10f) ? "0.0" : "0") : "–");
		__builder.OpenElement(101, "small");
		__builder.AddContent(102, Metrik ? "km" : "mi");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(103, "div");
		__builder.AddAttribute(104, "class", "kk-yer");
		RenderTreeBuilder renderTreeBuilder3 = __builder;
		string? textContent3;
		if (flag2)
		{
			textContent3 = (string.IsNullOrEmpty(tele.configString.cityDst) ? "GPS rotası açık" : ("→ " + tele.configString.cityDst));
		}
		else
		{
			textContent3 = "GPS'te rota yok";
		}
		renderTreeBuilder3.AddContent(105, textContent3);
		__builder.CloseElement();
		__builder.OpenElement(106, "div");
		__builder.AddAttribute(107, "class", "kk-olculer");
		(string, string)[] array4 = new (string, string)[4]
		{
			(flag2 ? Sure(tele.truckFloat.routeTime) : "–", "Kalan süre"),
			((oyunBagli && tele.configFloat.fuelCapacity > 0f) ? $"%{Math.Round(100f * tele.truckFloat.fuel / tele.configFloat.fuelCapacity)}" : "–", "Yakıt"),
			((oyunBagli && tele.truckBool.cruiseControl) ? Math.Round(HizCevir(tele.truckFloat.cruiseControlSpeed)).ToString() : "Kapalı", "Sabitleyici"),
			((num2 > 0f) ? $"%{Math.Round(num / num2 * 100f)}" : "–", "Hız / sınır")
		};
		for (int num14 = 0; num14 < array4.Length; num14++)
		{
			var (textContent4, textContent5) = array4[num14];
			__builder.OpenElement(108, "div");
			__builder.AddAttribute(109, "class", "kp-olcu");
			__builder.OpenElement(110, "b");
			__builder.AddContent(111, textContent4);
			__builder.CloseElement();
			__builder.OpenElement(112, "span");
			__builder.AddContent(113, textContent5);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.OpenElement(114, "div");
		__builder.AddAttribute(115, "class", "kp-ilerleme");
		__builder.AddAttribute(116, "title", "Hız / sınır");
		__builder.OpenElement(117, "div");
		__builder.AddAttribute(118, "style", "width:" + F((num2 > 0f) ? Math.Clamp(num / num2 * 100f, 0f, 100f) : 0f) + "%");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(119, "button");
		__builder.AddAttribute(120, "type", "button");
		__builder.AddAttribute(121, "class", "kk-instagram");
		__builder.AddAttribute(122, "title", "ARC'ın Instagram hesabı");
		__builder.AddAttribute(123, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			OpenInBrowser("https://www.instagram.com/arcapp.tr/");
		}));
		__builder.AddMarkupContent(124, "<svg viewBox=\"0 0 24 24\" width=\"16\" height=\"16\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" aria-hidden=\"true\"><rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"5\"></rect><circle cx=\"12\" cy=\"12\" r=\"4\"></circle><circle cx=\"17.5\" cy=\"6.5\" r=\"1\" fill=\"currentColor\"></circle></svg><span>@arcapp.tr</span><small>Instagram</small>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseRegion();
		__builder.AddMarkupContent(207, "\r\n\r\n    ");
		__builder.OpenElement(208, "section");
		__builder.AddAttribute(209, "class", "kp-kart");
		__builder.AddMarkupContent(210, "<style>.dk-ust{display:flex;align-items:center;gap:16px;margin-bottom:20px}.dk-ust h3{margin:0;font-size:17px;font-weight:650;color:#fff}.dk-arac-durum{margin-left:auto;font-size:12px;color:#9b93b7}.dk-arac{display:flex;gap:4px;padding:4px;border-radius:99px;background:#0c0a12;border:1px solid rgba(167,139,250,.13)}.dk-arac button{display:flex;align-items:center;gap:8px;padding:8px 16px;border:0;border-radius:99px;background:transparent;color:#9b93b7;font-size:13px;font-weight:650;cursor:pointer}.dk-arac button svg{width:16px;height:16px}.dk-arac button.dk-secili{background:#8b5cf6;color:#fff;padding:8px 16px}.dk-dock{display:flex;flex-wrap:wrap;gap:14px}.dk-kume{display:flex;flex-direction:column;gap:12px}.dk-kume>b{padding-left:4px;font-size:11px;font-weight:700;letter-spacing:.14em;text-transform:uppercase;color:#6f6889}.dk-dugmeler{display:flex;gap:6px;padding:16px 12px 12px;border-radius:20px;background:rgba(12,10,18,.55);border:1px solid rgba(167,139,250,.12)}.dk-d{position:relative;width:80px;display:flex;flex-direction:column;align-items:center;gap:9px;text-align:center}.dk-yuv{width:62px;height:62px;border-radius:50%;display:grid;place-items:center;border:1px solid rgba(167,139,250,.12);background:#251f36;color:#9b93b7;cursor:pointer;transition:transform .15s,box-shadow .2s,background .2s}.dk-yuv svg{width:24px;height:24px}.dk-yuv:hover{transform:translateY(-2px)}.dk-yuv:focus-visible,.dk-rozet:focus-visible,.dk-arac button:focus-visible,.dk-kenar:focus-visible{outline:2px solid #c4b5fd;outline-offset:3px}.dk-d.a .dk-yuv{background:radial-gradient(circle at 35% 30%,#a78bfa,#7c3aed 70%);color:#fff;border-color:transparent;box-shadow:0 0 0 4px rgba(139,92,246,.18),0 10px 24px -8px rgba(139,92,246,.9)}.dk-d.acilan .dk-yuv{outline:2px solid #fff;outline-offset:4px}.dk-ad{min-height:30px;font-size:12px;font-weight:600;line-height:1.25;color:#9b93b7}.dk-d.a .dk-ad{color:#f3f0ff}.dk-rozet{position:absolute;top:-4px;right:6px;z-index:2;width:24px;height:24px;border-radius:50%;display:grid;place-items:center;padding:0;background:#1c1729;border:1px solid rgba(167,139,250,.32);color:#a78bfa;cursor:pointer}.dk-rozet svg{width:14px;height:14px}.dk-d.acilan .dk-rozet{background:#8b5cf6;color:#fff;border-color:transparent}.dk-cekmece{margin-top:20px;padding:18px 22px;border-radius:18px;background:#1c1729;border:1px solid rgba(167,139,250,.28);display:flex;align-items:center;flex-wrap:wrap;gap:28px}.dk-c-bas{display:flex;align-items:center;gap:14px;padding-right:24px;border-right:1px solid rgba(167,139,250,.12);min-width:280px;max-width:360px;position:relative}.dk-c-ik{flex:none;width:46px;height:46px;border-radius:50%;display:grid;place-items:center;background:radial-gradient(circle at 35% 30%,#a78bfa,#7c3aed 70%);color:#fff}.dk-c-ik svg{width:22px;height:22px}.dk-c-bas h4{margin:0;font-size:15px;font-weight:700;color:#fff}.dk-c-bas p{margin:3px 0 0;font-size:12px;line-height:1.4;color:#9b93b7}.dk-kapat{position:absolute;top:-6px;right:6px;width:22px;height:22px;border:0;border-radius:50%;background:transparent;color:#6f6889;font-size:18px;line-height:1;cursor:pointer}.dk-kapat:hover{color:#fff}.dk-kay{flex:1;min-width:280px;display:grid;grid-template-columns:auto 1fr auto;align-items:center;gap:14px;cursor:pointer}.dk-renk{width:30px;height:30px;border-radius:50%}.dk-kay-orta small{display:block;margin-bottom:8px;font-size:12px;color:#9b93b7}.dk-kay input{-webkit-appearance:none;appearance:none;width:100%;height:8px;margin:0;border-radius:99px;background:linear-gradient(90deg,var(--iz) var(--p),#251f36 var(--p));cursor:pointer}.dk-kay input::-webkit-slider-thumb{-webkit-appearance:none;width:22px;height:22px;border-radius:50%;background:#fff;box-shadow:0 2px 10px rgba(0,0,0,.5)}.dk-kay input:focus-visible{outline:2px solid #c4b5fd;outline-offset:6px}.dk-kay em{min-width:50px;font-style:normal;font-size:15px;font-weight:700;text-align:right;color:#fff}.dk-kenarlar{flex:1;display:grid;grid-template-columns:repeat(4,minmax(120px,1fr));gap:12px}.dk-kenar{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;border:1px solid rgba(167,139,250,.13);background:#15111f;color:#f3f0ff;text-align:left;cursor:pointer}.dk-kenar.dk-secili{border-color:#8b5cf6;background:rgba(139,92,246,.14)}.dk-kenar b{display:block;font-size:14px}.dk-kenar small{display:block;margin-top:2px;font-size:12px;color:#9b93b7}.dk-mini{flex:none;position:relative;width:44px;height:28px;border-radius:5px;border:1.5px solid #9b93b7}.dk-mini i{position:absolute;border-radius:2px;background:#9b93b7}.dk-kenar.dk-secili .dk-mini{border-color:#a78bfa}.dk-kenar.dk-secili .dk-mini i{background:#a78bfa}.dk-bilgi{flex:1;display:flex;flex-wrap:wrap;gap:12px 28px;font-size:13px;line-height:1.45;color:#d8d2ec}.dk-bilgi span{flex:1;min-width:240px}.dk-bilgi b{display:block;margin-bottom:2px;font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:#a78bfa}.dk-ipucu{margin:14px 0 0;font-size:12px;text-align:center;color:#6f6889}.dk-test{position:absolute;top:-4px;left:4px;z-index:2;padding:2px 5px;border-radius:6px;font-size:9px;font-weight:800;line-height:1.2;letter-spacing:.08em;background:#2b2210;color:#fbbf24;border:1px solid rgba(251,191,36,.45);cursor:help}.dk-ipucu-test{margin:6px 0 0;font-size:12px;text-align:center;color:#c9a54a}.dk-test-ic{display:inline-block;margin-right:4px;padding:1px 5px;border-radius:5px;font-size:9px;font-weight:800;letter-spacing:.08em;background:#2b2210;color:#fbbf24;border:1px solid rgba(251,191,36,.45);vertical-align:1px}.dk-disli{color:#a78bfa}</style>");
		bool showRoadArrows = OverlaySettingsHandler.Current.GetSettings().ShowRoadArrows;
		bool showDriveHud = OverlaySettingsHandler.Current.GetSettings().ShowDriveHud;
		bool hedefteDur = ArcSurusAyar.HedefteDur;
		ArcSurusAyar.DurumDinle();
		string servisDurumu = ArcSurusAyar.ServisDurumu;
		AracModu mod = AracAyar.Mod;
		AracProfili aracProfili;
		if (oyunBagli)
		{
			aracProfili = AracAyar.Aktif(tele.configString.truckBrandId, tele.configString.truckId, tele.configString.truckName, tele.trailers.Any((TrailerInfo t) => t.comBool.attached), tele.configVector.truckWheelPositions, tele.configUI.truckWheelCount);
		}
		else
		{
			aracProfili = ((mod == AracModu.Otobus) ? AracProfilleri.Genel : null);
		}
		string text4;
		if (oyunBagli)
		{
			text4 = ((tele.multiplayerTimeOffset != 0L) ? "TruckersMP" : "Tek oyunculu");
		}
		else
		{
			text4 = "oyun bekleniyor";
		}
		string textContent6 = ((aracProfili != null) ? ("OTOBÜS · " + aracProfili.Ad) : "TIR") + " · " + ((mod == AracModu.Otomatik) ? "otomatik algılandı" : "elle seçildi") + " · " + text4;
		bool durumCubugu = ArcSurusAyar.DurumCubugu;
		bool durum = ArcKabinTepki.Durum;
		IPlugin plugin = Eklenti("tumppi066.internalvisualization");
		IPlugin plugin2 = Eklenti("zkhan4509.realforcefeedback");
		IPlugin plugin3 = Eklenti("arc.discord");
		__builder.OpenElement(211, "div");
		__builder.AddAttribute(212, "class", "dk-ust");
		__builder.AddMarkupContent(213, "<h3>Hızlı kontroller</h3>");
		__builder.OpenElement(214, "span");
		__builder.AddAttribute(215, "class", "dk-arac-durum");
		__builder.AddContent(216, textContent6);
		__builder.CloseElement();
		__builder.OpenElement(217, "div");
		__builder.AddAttribute(218, "class", "dk-arac");
		__builder.AddAttribute(219, "role", "radiogroup");
		__builder.AddAttribute(220, "aria-label", "Araç modu");
		(AracModu, string, string)[] array5 = new (AracModu, string, string)[3]
		{
			(AracModu.Otomatik, "Otomatik", ""),
			(AracModu.Tir, "TIR", "<path d='M2 7h12v9H2zM14 10h4l3 3v3h-7z'/><circle cx='6' cy='17.5' r='1.7'/><circle cx='17' cy='17.5' r='1.7'/>"),
			(AracModu.Otobus, "OTOBÜS", "<rect x='4' y='3' width='16' height='14' rx='2.5'/><path d='M4 10h16M7.5 17v2.5M16.5 17v2.5'/>")
		};
		for (int num15 = 0; num15 < array5.Length; num15++)
		{
			(AracModu, string, string) tuple8 = array5[num15];
			AracModu item8 = tuple8.Item1;
			string item9 = tuple8.Item2;
			string item10 = tuple8.Item3;
			AracModu secilen = item8;
			__builder.OpenElement(221, "button");
			__builder.AddAttribute(222, "type", "button");
			__builder.AddAttribute(223, "role", "radio");
			__builder.AddAttribute(224, "aria-checked", (mod == item8) ? "true" : "false");
			__builder.AddAttribute(225, "class", (mod == item8) ? "dk-secili" : "");
			__builder.AddAttribute(226, "title", "Araç modu: " + item9 + ". Otobüs modu otobüsün ölçülerine göre ayrı sürer; tır ayarlarına dokunmaz.");
			__builder.AddAttribute(227, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				AracAyar.Yaz("VehicleMode", (int)secilen);
			}));
			if (item10.Length > 0)
			{
				__builder.AddContent(228, Ikon(item10));
			}
			__builder.AddContent(229, item9);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(230, "div");
		__builder.AddAttribute(231, "class", "dk-dock");
		DkKume(__builder, 1240, "Sürüş");
		DkDugme(__builder, 241, "<path d='M4 16a8 8 0 1 1 16 0'/><path d='M12 16l5-5'/>", "Sınırsız hız", "Hız sınırı uygulanmaz; hızı aşağıdaki Sürüş davranışı'ndan seçersin", UnlimitedSpeed, ToggleUnlimitedSpeed);
		DkDugme(__builder, 242, "<path d='M12 21s7-6.2 7-11a7 7 0 1 0-14 0c0 4.8 7 11 7 11z'/><circle cx='12' cy='10' r='2.5'/>", "Hedefte dur", "GPS rotasının sonunda aracı durdurur", hedefteDur, () =>
		{
			if (ArcSurusAyar.HedefteDur)
			{
				ArcSurusAyar.HedefteDur = false;
			}
			else
			{
				hedefUyariAcik = true;
			}
		});
		DkDugme(__builder, 243, "<path d='M9 7l-5 5 5 5M15 7l5 5-5 5'/>", "Sinyalle şerit", "Sola/sağa sinyal verince Auto Drive o şeride geçer; kapalıyken sinyal yalnız sinyaldir", AracAyar.SinyalleSeritDegistir, () =>
		{
			AracAyar.Yaz("SignalLaneChange", !AracAyar.SinyalleSeritDegistir);
		});
		DkDugme(__builder, 244, "<path d='M5 18h14'/><path d='M8 14l2.5-6h3L16 14'/><path d='M3 10l3 1.5M21 10l-3 1.5'/>", "Sollanınca yavaşla", "Solundan ya da sağından biri sollarken kısa süre hız düşürüp yol verir", AracAyar.SollanincaYavasla, () =>
		{
			AracAyar.Yaz("YieldWhenOvertaken", !AracAyar.SollanincaYavasla);
		});
		DkDugme(__builder, 245, "<path d='M5 21V5a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v16M4 21h12M5 10h10'/><path d='M15 8l3 3v6a1.5 1.5 0 0 0 3 0V9l-3-3'/>", "Otomatik yakıt", $"Yakıt %{MathF.Round(ArcSurusAyar.YakitYuzde)} altına inince benzinliğe girer, doldurur, devam eder", ArcSurusAyar.OtoYakit, () =>
		{
			ArcSurusAyar.OtoYakit = !ArcSurusAyar.OtoYakit;
		}, "servis", test: true);
		DkDugme(__builder, 246, "<path d='M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z'/>", "Otomatik mola", $"Molaya {MathF.Round(ArcSurusAyar.MolaDakika)} dk kala dinlenme alanına girer, uyur, devam eder", ArcSurusAyar.OtoMola, () =>
		{
			ArcSurusAyar.OtoMola = !ArcSurusAyar.OtoMola;
		}, "servis", test: true);
		DkDugme(__builder, 247, "<path d='M4 17l5-5-5-5'/><path d='M11 17l5-5-5-5'/><path d='M18 7v10'/>", "Hızlı sollama", "Otomatik sollama açıkken: yavaş aracın arkasında 2 saniye kalınca uzaklığa bakmadan sollar. Kapalıyken yalnız 70 m içindeki, belirgin yavaş araç sollanır", AracAyar.HizliSollama, () =>
		{
			AracAyar.Yaz("OvertakeQuick", !AracAyar.HizliSollama);
		}, null, test: true);
		__builder.CloseElement();
		__builder.CloseElement();
		DkKume(__builder, 1250, "Oyun içi");
		DkDugme(__builder, 251, "<path d='M12 20V6M7 11l5-5 5 5'/>", "Yol okları", "GPS rotası yolda oklarla görünür", showRoadArrows, ToggleRoadArrows);
		DkDugme(__builder, 252, "<rect x='5' y='8' width='14' height='9' rx='2'/><path d='M8 17v2M16 17v2M7 8l1.5-3h7L17 8'/>", "Öndeki araç", "Oyunda öndeki aracı işaretler", showDriveHud, ToggleDriveHud);
		DkDugme(__builder, 253, "<rect x='3' y='4' width='18' height='16' rx='2'/><path d='M7 7.5h10'/>", "Durum çubuğu", "Auto Drive küçükken oyunun kenarında neyin çalıştığını gösterir", durumCubugu, () =>
		{
			ArcSurusAyar.DurumCubugu = !ArcSurusAyar.DurumCubugu;
		}, "cubuk");
		DkDugme(__builder, 255, "<path d='M3 3l18 18'/><path d='M10.6 10.6a2 2 0 0 0 2.8 2.8'/><path d='M9.9 5.1A9.6 9.6 0 0 1 12 5c6.4 0 10 7 10 7a17 17 0 0 1-3.3 4.2M6.6 6.6C3.9 8.4 2 12 2 12s3.6 7 10 7c1.7 0 3.2-.4 4.5-1.1'/>", "Yayında gizle", "Şerit çizgisi OBS / Discord yayınında görünmez, yalnız sen görürsün. Oyun pencereli ya da kenarlıksız olmalı; yol okları ve öndeki araç işareti yayında görünür, istemezsen onları kapat", AracAyar.YayindaGizle, () =>
		{
			AracAyar.Yaz("HideFromStream", !AracAyar.YayindaGizle);
		});
		if (plugin != null)
		{
			DkDugme(__builder, 254, "<circle cx='12' cy='12' r='3'/><path d='M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z'/>", "ARC Vision", "Yolu, şeritleri ve aracın konumunu canlı gösterir", plugin._IsRunning, () =>
			{
				ToggleEklenti("tumppi066.internalvisualization");
			});
		}
		__builder.CloseElement();
		__builder.CloseElement();
		DkKume(__builder, 1260, "Kabin");
		DkDugme(__builder, 261, "<path d='M9 18h6M10 21h4'/><path d='M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z'/>", "Kabin ışığı", "Frende kabin kırmızı, sinyalde o taraf turuncu yanar", durum, ArcKabinTepki.Degistir, "isik");
		__builder.CloseElement();
		__builder.CloseElement();
		if (plugin2 != null || plugin3 != null || ArcTelefon.Kurulu)
		{
			DkKume(__builder, 1270, "Bağlantı");
			if (plugin2 != null)
			{
				DkDugme(__builder, 271, "<circle cx='12' cy='12' r='9'/><circle cx='12' cy='12' r='2.5'/><path d='M3.5 11h6M14.5 11h6M12 14.5V21'/>", "Direksiyon", "Otopilot dönerken direksiyon setin de döner, güç geri bildirimi verir", plugin2._IsRunning, () =>
				{
					ToggleEklenti("zkhan4509.realforcefeedback");
				}, null, test: true);
			}
			if (plugin3 != null)
			{
				DkDugme(__builder, 272, "<path d='M5 6h14v9H9l-4 3z'/>", "Discord durumu", "Discord profilinde ARC ile sürdüğünü ve hızını gösterir", plugin3._IsRunning, () =>
				{
					ToggleEklenti("arc.discord");
				});
			}
			if (ArcTelefon.Kurulu)
			{
				DkDugme(__builder, 273, "<rect x='7' y='2.5' width='10' height='19' rx='2.5'/><path d='M11 18.5h2'/>", "ARC Telefon", "Sol Alt: fare telefona geçer, araç sürülmeye devam eder. Ctrl+Shift+P: göster, gizle", ArcTelefon.Istek, ArcTelefon.Degistir);
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (dkCekmece == "isik")
		{
			DkCekmeceAc(__builder, 1280, "<path d='M9 18h6M10 21h4'/><path d='M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z'/>", "Kabin ışığı", durum ? "Frende kırmızı, sinyalde o taraf turuncu yanar. Parlaklığı buradan ayarla." : "Şu an kapalı; ayarlar açınca geçerli olur. Parlaklığı buradan ayarla.");
			DkKaydirici(__builder, 1290, "Fren ışığı", "#ff2a1e", "#ff4a3a", ArcKabinTepki.FrenGucu, (float v) =>
			{
				ArcKabinTepki.FrenGucu = v;
			});
			DkKaydirici(__builder, 1300, "Sinyal ışığı", "#ff8c00", "#ffa030", ArcKabinTepki.SinyalGucu, (float v) =>
			{
				ArcKabinTepki.SinyalGucu = v;
			});
			__builder.CloseElement();
		}
		else if (dkCekmece == "cubuk")
		{
			DkCekmeceAc(__builder, 1280, "<rect x='3' y='4' width='18' height='16' rx='2'/><path d='M7 7.5h10'/>", "Durum çubuğu", durumCubugu ? "Oyunun hangi kenarında görünsün? Oyun pencereli ya da kenarlıksız tam ekranda olmalı." : "Şu an kapalı. Oyunun hangi kenarında görünsün?");
			int durumCubuguKenar = ArcSurusAyar.DurumCubuguKenar;
			__builder.OpenElement(1290, "div");
			__builder.AddAttribute(1291, "class", "dk-kenarlar");
			__builder.AddAttribute(1292, "role", "radiogroup");
			__builder.AddAttribute(1293, "aria-label", "Çubuğun yeri");
			(string, string, string)[] array6 = new (string, string, string)[4]
			{
				("Üst", "Ortada, en üstte", "left:8px;right:8px;top:3px;height:4px"),
				("Alt", "Hız ve harita arasında", "left:8px;right:8px;bottom:3px;height:4px"),
				("Sol", "Dikey, ortada", "top:5px;bottom:5px;left:3px;width:4px"),
				("Sağ", "Dikey, ortada", "top:5px;bottom:5px;right:3px;width:4px")
			};
			for (int num16 = 0; num16 < array6.Length; num16++)
			{
				int secim = num16;
				__builder.OpenElement(1294, "button");
				__builder.AddAttribute(1295, "type", "button");
				__builder.AddAttribute(1296, "role", "radio");
				__builder.AddAttribute(1297, "aria-checked", (durumCubuguKenar == num16) ? "true" : "false");
				__builder.AddAttribute(1298, "class", "dk-kenar" + ((durumCubuguKenar == num16) ? " dk-secili" : ""));
				__builder.AddAttribute(1299, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ArcSurusAyar.DurumCubuguKenar = secim;
				}));
				__builder.AddMarkupContent(1300, "<span class=\"dk-mini\"><i style=\"" + array6[num16].Item3 + "\"></i></span><span><b>" + array6[num16].Item1 + "</b><small>" + array6[num16].Item2 + "</small></span>");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (dkCekmece == "servis")
		{
			DkCekmeceAc(__builder, 1280, "<path d='M5 21V5a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v16M4 21h12M5 10h10'/><path d='M15 8l3 3v6a1.5 1.5 0 0 0 3 0V9l-3-3'/>", "Otomatik yakıt ve mola", string.IsNullOrEmpty(servisDurumu) ? "Şu an bekleyen bir yakıt ya da mola yok." : ("Şu an: " + servisDurumu));
			__builder.OpenElement(1290, "div");
			__builder.AddAttribute(1291, "class", "dk-bilgi");
			__builder.AddMarkupContent(1292, $"<span><b>Yakıt</b>%{MathF.Round(ArcSurusAyar.YakitYuzde)} altına inince en yakın benzinliğe girer, Enter ile doldurur, devam eder.</span><span><b>Mola</b>Molaya {MathF.Round(ArcSurusAyar.MolaDakika)} dk kala dinlenme alanına girer, uyur, devam eder.</span>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(1310, "<p class=\"dk-ipucu\">Düğmeye bas: aç / kapat · <span class=\"dk-disli\">⚙</span> işaretine bas: ayarlarını aç</p>");
		__builder.AddMarkupContent(1311, "<p class=\"dk-ipucu-test\"><span class=\"dk-test-ic\">TEST</span> işaretli özellikler ve gişe geçişi test aşamasında: her durumda doğru çalışmayabilir, direksiyonun başında ol.</p>");
		StateSettings surus = StateSettingsHandler.Current.GetSettings();
		__builder.OpenRegion(9400);
		__builder.OpenElement(1, "div");
		__builder.AddAttribute(2, "class", "arc-palet");
		__builder.AddAttribute(3, "style", "--ok-renk:#A78BFA;grid-template-columns:minmax(0,1fr);width:100%");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "arc-palet-govde");
		__builder.AddAttribute(6, "style", "flex:1 1 auto;width:100%");
		__builder.AddMarkupContent(7, "<div class=\"arc-palet-baslik\"><span>Sürüş davranışı</span></div>");
		__builder.OpenComponent<Slider>(8);
		__builder.AddComponentParameter(9, "Title", "Sinyal süresi");
		__builder.AddComponentParameter(10, "Description", "Dönüşten ve şerit değişiminden kaç saniye önce sinyal verilsin. 0 seçilirse kavşağa girerken verilir.");
		__builder.AddComponentParameter(11, "Suffix", " sn");
		__builder.AddComponentParameter(12, "Value", surus.IndicatorLeadSeconds);
		__builder.AddComponentParameter(13, "Min", 0f);
		__builder.AddComponentParameter(14, "Max", 10f);
		__builder.AddComponentParameter(15, "Step", 1f);
		__builder.AddComponentParameter(16, "ValueChanged", EventCallback.Factory.Create(this, (float value) =>
		{
			surus.IndicatorLeadSeconds = value;
			StateSettingsHandler.Current.Save();
		}));
		__builder.CloseComponent();
		__builder.OpenComponent<Slider>(17);
		__builder.AddComponentParameter(18, "Title", "Sınırsız yol hızı");
		__builder.AddComponentParameter(19, "Description", "Sınırsız hız açıkken ve sınırı olmayan yollarda gidilecek hız. 0 seçilirse Maksimum Hız'a, o da kapalıysa tırın çıkabildiği en yüksek hıza çıkılır.");
		__builder.AddComponentParameter(20, "Suffix", " km/s");
		__builder.AddComponentParameter(21, "Value", surus.NoLimitSpeed * 3.6f);
		__builder.AddComponentParameter(22, "Min", 0f);
		__builder.AddComponentParameter(23, "Max", 250f);
		__builder.AddComponentParameter(24, "Step", 5f);
		__builder.AddComponentParameter(25, "ValueChanged", EventCallback.Factory.Create(this, (float value) =>
		{
			surus.NoLimitSpeed = value / 3.6f;
			StateSettingsHandler.Current.Save();
		}));
		__builder.CloseComponent();
		__builder.OpenComponent<Switch>(26);
		__builder.AddComponentParameter(27, "Title", "Arkadan gelen aracı gözet");
		__builder.AddComponentParameter(28, "Description", "Yan şerit doluysa ya da arkadan hızlı araç geliyorsa şerit değiştirmeyi bekletir. Sollanınca yavaşlamak Hızlı kontroller > Sürüş'teki ayrı anahtardır.");
		__builder.AddComponentParameter(29, "Value", surus.WatchRearTraffic);
		__builder.AddComponentParameter(30, "ValueChanged", EventCallback.Factory.Create(this, (bool value) =>
		{
			surus.WatchRearTraffic = value;
			StateSettingsHandler.Current.Save();
		}));
		__builder.CloseComponent();
		__builder.OpenComponent<Switch>(31);
		__builder.AddComponentParameter(32, "Title", "Otomatik sollama (TEST)");
		__builder.AddComponentParameter(33, "Description", "Test aşamasında, her durumda doğru çalışmayabilir; direksiyonun başında ol. Öndeki araç yavaşsa aynı yöndeki boş şeritten geçer, sonra şeridine döner. Sağını solunu kontrol eder, geçmeden önce ekranda haber verir. Karşı şeride çıkmaz.");
		__builder.AddComponentParameter(34, "Value", surus.OvertakeEnabled);
		__builder.AddComponentParameter(35, "ValueChanged", EventCallback.Factory.Create(this, (bool value) =>
		{
			surus.OvertakeEnabled = value;
			StateSettingsHandler.Current.Save();
		}));
		__builder.CloseComponent();
		if (surus.OvertakeEnabled)
		{
			__builder.OpenComponent<Switch>(36);
			__builder.AddComponentParameter(37, "Title", "Sollamadan önce aracı izle");
			__builder.AddComponentParameter(38, "Description", "Açıkken öndeki araç 5 saniye izlenir; hızlanmıyorsa sollanır. Kapalıyken yan şerit boşsa beklemeden sollanır.");
			__builder.AddComponentParameter(39, "Value", surus.OvertakeWatchFirst);
			__builder.AddComponentParameter(40, "ValueChanged", EventCallback.Factory.Create(this, (bool value) =>
			{
				surus.OvertakeWatchFirst = value;
				StateSettingsHandler.Current.Save();
			}));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<Slider>(41);
		__builder.AddComponentParameter(42, "Title", "Işıksız kavşak hızı");
		__builder.AddComponentParameter(43, "Description", "Işığı olmayan kavşaklara (levha olsun olmasın) bu hızın üstünde girilmez. Kavşak yol parçasından tanınır, karşı trafiğe yol verilmez; yalnız yavaşlanır. 0 seçilirse kapalı.");
		__builder.AddComponentParameter(44, "Suffix", " km/s");
		__builder.AddComponentParameter(45, "Value", surus.JunctionSpeed * 3.6f);
		__builder.AddComponentParameter(46, "Min", 0f);
		__builder.AddComponentParameter(47, "Max", 60f);
		__builder.AddComponentParameter(48, "Step", 5f);
		__builder.AddComponentParameter(49, "ValueChanged", EventCallback.Factory.Create(this, (float value) =>
		{
			surus.JunctionSpeed = value / 3.6f;
			StateSettingsHandler.Current.Save();
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseRegion();
		if (hedefteDur)
		{
			ArcSurusAyar.DurumDinle();
			__builder.OpenRegion(9300);
			__builder.OpenElement(1, "div");
			__builder.AddAttribute(2, "class", "arc-palet");
			__builder.AddAttribute(3, "style", "--ok-renk:#A78BFA;grid-template-columns:auto minmax(0,1fr);width:100%");
			__builder.AddMarkupContent(4, "<div class=\"arc-palet-onizleme\" aria-hidden=\"true\"><svg viewBox=\"0 0 120 60\" fill=\"none\" stroke=\"#A78BFA\" stroke-width=\"3\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M60 52s17-14 17-27a17 17 0 1 0-34 0c0 13 17 27 17 27z\"/><circle cx=\"60\" cy=\"25\" r=\"6\"/></svg></div>");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "arc-palet-govde");
			__builder.AddAttribute(60, "style", "flex:1 1 auto;width:100%");
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "arc-palet-baslik");
			__builder.AddMarkupContent(9, "<span>Hedefte dur</span>");
			__builder.OpenElement(10, "code");
			__builder.AddContent(11, ArcSurusAyar.Durum);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<Slider>(12);
			__builder.AddComponentParameter(13, "Title", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck("Hedefe kalan pay"));
			__builder.AddComponentParameter(14, "Description", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck("Tır, GPS rotasının sonuna bu kadar kala durur. Direksiyonu durana kadar otopilot tutar, duruşa yakın otopilot kapanır."));
			__builder.AddComponentParameter(15, "Suffix", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(" m"));
			__builder.AddComponentParameter(16, "Value", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(ArcSurusAyar.Pay));
			__builder.AddComponentParameter(17, "ValueChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (float value) =>
			{
				ArcSurusAyar.Pay = value;
			})));
			__builder.AddComponentParameter(18, "Min", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(2f));
			__builder.AddComponentParameter(19, "Max", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(40f));
			__builder.AddComponentParameter(20, "Step", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(1f));
			__builder.AddComponentParameter(21, "Class", "w-full");
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseRegion();
		}
		if (showRoadArrows)
		{
			string roadArrowColor = OverlaySettingsHandler.Current.GetSettings().RoadArrowColor ?? "#FFFFFF";
			bool flag6 = OkRenkleri.Any(((string Renk, string Ad) r) => string.Equals(r.Renk, roadArrowColor, StringComparison.OrdinalIgnoreCase));
			__builder.OpenRegion(257);
			__builder.OpenElement(1, "div");
			__builder.AddAttribute(2, "class", "arc-palet");
			__builder.AddAttribute(3, "style", "--ok-renk:" + roadArrowColor);
			__builder.AddMarkupContent(4, "<div class=\"arc-palet-onizleme\" aria-hidden=\"true\"><svg viewBox=\"0 0 120 60\"><g class=\"arc-ok-akis\"><path d=\"M20 46 L60 14 L100 46\" /><path d=\"M20 46 L60 14 L100 46\" /><path d=\"M20 46 L60 14 L100 46\" /></g></svg></div>");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "arc-palet-govde");
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "arc-palet-baslik");
			__builder.AddMarkupContent(9, "<span>Ok rengi</span>");
			__builder.OpenElement(10, "code");
			__builder.AddContent(11, roadArrowColor.ToUpperInvariant());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(12, "div");
			__builder.AddAttribute(13, "class", "arc-palet-renkler");
			(string, string)[] okRenkleri = OkRenkleri;
			for (int num17 = 0; num17 < okRenkleri.Length; num17++)
			{
				(string, string) tuple9 = okRenkleri[num17];
				string renk = tuple9.Item1;
				string item11 = tuple9.Item2;
				bool flag7 = string.Equals(roadArrowColor, renk, StringComparison.OrdinalIgnoreCase);
				__builder.OpenElement(14, "button");
				__builder.AddAttribute(15, "title", item11);
				__builder.AddAttribute(16, "aria-label", item11);
				__builder.AddAttribute(17, "aria-pressed", flag7);
				__builder.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					OkRengi(renk);
				}));
				__builder.AddAttribute(19, "class", "arc-renk" + (flag7 ? " secili" : ""));
				__builder.AddAttribute(20, "style", "--renk:" + renk);
				__builder.CloseElement();
			}
			__builder.OpenElement(21, "label");
			__builder.AddAttribute(22, "class", "arc-renk arc-renk-ozel" + ((!flag6) ? " secili" : ""));
			__builder.AddAttribute(23, "title", "Özel renk");
			__builder.AddAttribute(24, "style", "--renk:" + roadArrowColor);
			__builder.OpenElement(25, "input");
			__builder.AddAttribute(26, "type", "color");
			__builder.AddAttribute(27, "title", "Özel renk");
			__builder.AddAttribute(28, "aria-label", "Özel renk");
			__builder.AddAttribute(29, "value", roadArrowColor.ToLowerInvariant());
			__builder.AddAttribute(30, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
			{
				OkRengi(e.Value?.ToString());
			}));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseRegion();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(273, "\r\n\r\n    ");
		__builder.OpenElement(274, "div");
		__builder.AddAttribute(275, "class", "grid gap-[14px]");
		__builder.OpenElement(276, "section");
		__builder.AddAttribute(277, "class", "kp-kart");
		__builder.AddMarkupContent(278, "<div class=\"kp-kart-baslik\"><h3>Oyun içi pencereler</h3></div>\r\n            ");
		__builder.AddMarkupContent(279, "<p class=\"description text-[12px]! mb-2\">Oyunda kendiliğinden açılmazlar; göz düğmesiyle aç. Oyun duraklatılmışken ya da Alt+Tab ile çıkınca başlığından sürükleyip köşesinden boyutlandırabilirsin; sürerken sağ Alt'a basılı tut.</p>");
		foreach (var overlayWindow in OverlayWindows)
		{
			string item12 = overlayWindow.Title;
			bool item13 = overlayWindow.Open;
			string tt = item12;
			bool o = item13;
			__builder.OpenElement(280, "button");
			__builder.AddAttribute(281, "class", "kp-liste-satir" + (o ? " acik" : ""));
			__builder.AddAttribute(282, "title", o ? "Gizle" : "Göster");
			__builder.AddAttribute(283, "aria-pressed", o);
			__builder.AddAttribute(284, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				if (tt == "Performans (FPS)")
				{
					TogglePerformance();
				}
				else
				{
					ToggleOverlayWindow(tt, o);
				}
			}));
			__builder.OpenElement(285, "span");
			__builder.AddAttribute(286, "class", "text-[13px] truncate");
			__builder.AddContent(287, T.L(tt));
			__builder.CloseElement();
			__builder.AddMarkupContent(288, "\r\n                    ");
			__builder.OpenElement(289, "svg");
			__builder.AddAttribute(290, "width", "18");
			__builder.AddAttribute(291, "height", "18");
			__builder.AddAttribute(292, "viewBox", "0 0 24 24");
			__builder.AddAttribute(293, "fill", "none");
			__builder.AddAttribute(294, "stroke", "currentColor");
			__builder.AddAttribute(295, "stroke-width", "2");
			__builder.AddAttribute(296, "opacity", o ? "1" : ".45");
			__builder.AddAttribute(297, "aria-hidden", "true");
			__builder.AddMarkupContent(298, "<path d=\"M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z\"></path><circle cx=\"12\" cy=\"12\" r=\"3\"></circle>");
			if (!o)
			{
				__builder.AddMarkupContent(299, "<path d=\"M3 3l18 18\"></path>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenRegion(9100);
		__builder.OpenComponent<Dialog>(1);
		__builder.AddComponentParameter(2, "Open", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(hedefUyariAcik));
		__builder.AddComponentParameter(3, "OpenChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool acik) =>
		{
			hedefUyariAcik = acik;
		})));
		__builder.AddComponentParameter(4, "Class", "max-w-xl!");
		__builder.AddAttribute(5, "ChildContent", (RenderFragment)((RenderTreeBuilder b) =>
		{
			b.OpenElement(6, "div");
			b.AddAttribute(7, "class", "flex flex-col gap-3");
			b.AddMarkupContent(8, "<h2 class=\"font-bold text-[20px]\">Sorumluluk uyarısı</h2>");
			b.OpenElement(9, "p");
			b.AddAttribute(10, "class", "description text-[13px]!");
			b.AddContent(11, "Bu özellik yardımcı bir araçtır ve tırın işaretli konumda her zaman tam olarak durmasını GARANTİ ETMEZ. Trafik, rota değişikliği, oyun verisindeki gecikme veya yol yapısı nedeniyle tır erken durabilir, geç durabilir ya da hedefi geçebilir. Bu özelliği kullanırken oluşabilecek kaza, hasar, ceza, teslimat kaybı ve TruckersMP dahil her türlü hesap yaptırımı tamamen kullanıcının sorumluluğundadır; ARC Studio sorumlu tutulamaz. Sürüş boyunca kontrol sende kalır, gerektiğinde hemen müdahale etmelisin.");
			b.CloseElement();
			b.OpenElement(12, "div");
			b.AddAttribute(13, "class", "flex gap-2 justify-end");
			b.OpenElement(14, "button");
			b.AddAttribute(15, "class", "button");
			b.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				hedefUyariAcik = false;
			}));
			b.AddContent(17, "Vazgeç");
			b.CloseElement();
			b.OpenElement(18, "button");
			b.AddAttribute(19, "class", "button");
			b.AddAttribute(20, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				ArcSurusAyar.HedefteDurKabul();
				hedefUyariAcik = false;
			}));
			b.AddContent(21, "Okudum, sorumluluğu kabul ediyorum");
			b.CloseElement();
			b.CloseElement();
			b.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.CloseRegion();
		__builder.AddMarkupContent(436, "\r\n\r\n    ");
		__builder.OpenComponent<Dialog>(437);
		__builder.AddComponentParameter(438, "Open", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(tanitimAcik));
		__builder.AddComponentParameter(439, "OpenChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool flag8) =>
		{
			if (!flag8)
			{
				TanitimiKapat();
			}
		})));
		__builder.AddComponentParameter(440, "Class", "max-w-xl!");
		__builder.AddAttribute(441, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
		{
			ArcRehber.Adim adim2 = ArcRehber.Adimlar[tanitimAdim];
			renderTreeBuilder4.OpenElement(442, "div");
			renderTreeBuilder4.AddAttribute(443, "class", "flex flex-col gap-3");
			renderTreeBuilder4.OpenElement(444, "div");
			renderTreeBuilder4.AddAttribute(445, "class", "flex items-center justify-between");
			renderTreeBuilder4.OpenElement(446, "p");
			renderTreeBuilder4.AddAttribute(447, "class", "arc-etiket");
			renderTreeBuilder4.AddMarkupContent(448, "ETS2 AUTO DRIVE · ");
			renderTreeBuilder4.AddContent(449, tanitimAdim + 1);
			renderTreeBuilder4.AddContent(450, "/");
			renderTreeBuilder4.AddContent(451, ArcRehber.Adimlar.Length);
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(452, "\r\n                ");
			renderTreeBuilder4.OpenElement(453, "button");
			renderTreeBuilder4.AddAttribute(454, "class", "description text-[12px] hover:underline cursor-pointer");
			renderTreeBuilder4.AddAttribute(455, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)TanitimiKapat));
			renderTreeBuilder4.AddContent(456, "Atla");
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(457, "\r\n            ");
			renderTreeBuilder4.OpenElement(458, "h2");
			renderTreeBuilder4.AddAttribute(459, "class", "font-bold text-[20px]");
			renderTreeBuilder4.AddContent(460, adim2.Baslik);
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(461, "\r\n            ");
			renderTreeBuilder4.OpenElement(462, "p");
			renderTreeBuilder4.AddAttribute(463, "class", "description text-[13px]!");
			renderTreeBuilder4.AddContent(464, adim2.Aciklama);
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(465, "\r\n            ");
			renderTreeBuilder4.OpenElement(466, "ul");
			renderTreeBuilder4.AddAttribute(467, "class", "flex flex-col gap-1.5 text-[13px]");
			string[] maddeler = adim2.Maddeler;
			string[] array7 = maddeler;
			string[] array8 = array7;
			foreach (string textContent7 in array8)
			{
				renderTreeBuilder4.OpenElement(468, "li");
				renderTreeBuilder4.AddAttribute(469, "class", "flex gap-2");
				renderTreeBuilder4.AddMarkupContent(470, "<span class=\"text-accent\">•</span>");
				renderTreeBuilder4.OpenElement(471, "span");
				renderTreeBuilder4.AddContent(472, textContent7);
				renderTreeBuilder4.CloseElement();
				renderTreeBuilder4.CloseElement();
			}
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(473, "\r\n            ");
			renderTreeBuilder4.OpenElement(474, "div");
			renderTreeBuilder4.AddAttribute(475, "class", "flex gap-1.5 justify-center mt-1");
			for (int j = 0; j < ArcRehber.Adimlar.Length; j++)
			{
				renderTreeBuilder4.OpenElement(476, "span");
				renderTreeBuilder4.AddAttribute(477, "class", "h-1.5 rounded-full transition-all " + ((j == tanitimAdim) ? "w-6 bg-accent" : "w-1.5 bg-border"));
				renderTreeBuilder4.CloseElement();
			}
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(478, "\r\n            ");
			renderTreeBuilder4.OpenElement(479, "div");
			renderTreeBuilder4.AddAttribute(480, "class", "flex gap-2 mt-2");
			if (tanitimAdim > 0)
			{
				renderTreeBuilder4.OpenElement(481, "button");
				renderTreeBuilder4.AddAttribute(482, "class", "button");
				renderTreeBuilder4.AddAttribute(483, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					tanitimAdim--;
				}));
				renderTreeBuilder4.AddContent(484, "Geri");
				renderTreeBuilder4.CloseElement();
			}
			if (adim2.Yol != null)
			{
				renderTreeBuilder4.OpenElement(485, "button");
				renderTreeBuilder4.AddAttribute(486, "class", "button");
				renderTreeBuilder4.AddAttribute(487, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					TanitimdanGit(adim2.Yol);
				}));
				renderTreeBuilder4.AddContent(488, adim2.Dugme);
				renderTreeBuilder4.CloseElement();
			}
			if (tanitimAdim < ArcRehber.Adimlar.Length - 1)
			{
				renderTreeBuilder4.OpenElement(489, "button");
				renderTreeBuilder4.AddAttribute(490, "class", "button button-accent ml-auto");
				renderTreeBuilder4.AddAttribute(491, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					tanitimAdim++;
				}));
				renderTreeBuilder4.AddMarkupContent(492, "İleri");
				renderTreeBuilder4.CloseElement();
			}
			else
			{
				renderTreeBuilder4.OpenElement(493, "button");
				renderTreeBuilder4.AddAttribute(494, "class", "button button-accent ml-auto");
				renderTreeBuilder4.AddAttribute(495, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)TanitimiKapat));
				renderTreeBuilder4.AddContent(496, "Bitir");
				renderTreeBuilder4.CloseElement();
			}
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(497, "\r\n\r\n    ");
		__builder.OpenComponent<Dialog>(498);
		__builder.AddComponentParameter(499, "Open", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(NewsSettingsDialogOpen));
		__builder.AddComponentParameter(500, "OpenChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool newsSettingsDialogOpen) =>
		{
			NewsSettingsDialogOpen = newsSettingsDialogOpen;
		})));
		__builder.AddAttribute(501, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
		{
			renderTreeBuilder4.OpenElement(502, "div");
			renderTreeBuilder4.AddAttribute(503, "class", "flex flex-col gap-4");
			renderTreeBuilder4.OpenComponent<Switch>(504);
			renderTreeBuilder4.AddComponentParameter(505, "Title", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Show Plugin Updates")));
			renderTreeBuilder4.AddComponentParameter(506, "Description", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Show news articles about plugin updates, be that official or 3rd party plugins.")));
			renderTreeBuilder4.AddComponentParameter(507, "Value", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(WindowSettings.Current.ShowPluginUpdates));
			renderTreeBuilder4.AddComponentParameter(508, "ValueChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool showPluginUpdates) =>
			{
				WindowSettings.Current.ShowPluginUpdates = showPluginUpdates;
			})));
			renderTreeBuilder4.CloseComponent();
			renderTreeBuilder4.AddMarkupContent(509, "\r\n            ");
			renderTreeBuilder4.OpenComponent<Switch>(510);
			renderTreeBuilder4.AddComponentParameter(511, "Title", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Only Show Official News")));
			renderTreeBuilder4.AddComponentParameter(512, "Description", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Only show news articles from official sources, such as the ETS2LA team or it's developers.")));
			renderTreeBuilder4.AddComponentParameter(513, "Value", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(WindowSettings.Current.OnlyFromOfficialUsers));
			renderTreeBuilder4.AddComponentParameter(514, "ValueChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool onlyFromOfficialUsers) =>
			{
				WindowSettings.Current.OnlyFromOfficialUsers = onlyFromOfficialUsers;
			})));
			renderTreeBuilder4.CloseComponent();
			renderTreeBuilder4.AddMarkupContent(515, "\r\n            ");
			renderTreeBuilder4.OpenComponent<Switch>(516);
			renderTreeBuilder4.AddComponentParameter(517, "Title", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Translate News Articles")));
			renderTreeBuilder4.AddComponentParameter(518, "Description", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(T._("Translate news articles to your selected display language. This may take a while depending on the number of articles and your internet connection.")));
			renderTreeBuilder4.AddComponentParameter(519, "Value", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(WindowSettings.Current.TranslateNews));
			renderTreeBuilder4.AddComponentParameter(520, "ValueChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool translateNews) =>
			{
				WindowSettings.Current.TranslateNews = translateNews;
			})));
			renderTreeBuilder4.CloseComponent();
			renderTreeBuilder4.AddMarkupContent(521, "\r\n            ");
			renderTreeBuilder4.OpenElement(522, "p");
			renderTreeBuilder4.AddAttribute(523, "class", "description mt-2");
			renderTreeBuilder4.AddContent(524, T._("Press anywhere outside the dialog to close it."));
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(525, "\r\n\r\n    ");
		__builder.OpenComponent<Dialog>(526);
		__builder.AddComponentParameter(527, "Open", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(UserExpiredDialogueOpen));
		__builder.AddComponentParameter(528, "OpenChanged", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool flag8) =>
		{
			if (!flag8)
			{
				NetworkingClient.Current.TokenExpired = false;
			}
		})));
		__builder.AddAttribute(529, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
		{
			renderTreeBuilder4.OpenElement(530, "div");
			renderTreeBuilder4.AddAttribute(531, "class", "flex flex-col gap-4");
			renderTreeBuilder4.OpenElement(532, "p");
			renderTreeBuilder4.AddContent(533, T._("Your session has expired or you don't have a connection to our servers. Please log in again if you wish to use server-side features."));
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(534, "\r\n            ");
			renderTreeBuilder4.OpenElement(535, "button");
			renderTreeBuilder4.AddAttribute(536, "class", "button button-accent w-full! mt-3");
			renderTreeBuilder4.AddAttribute(537, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				NetworkingClient.Current.TokenExpired = false;
				Navigation.NavigateTo("/settings/account", forceLoad: true);
			}));
			renderTreeBuilder4.AddContent(538, T._("Go to Account Settings"));
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.AddMarkupContent(539, "\r\n            ");
			renderTreeBuilder4.OpenElement(540, "p");
			renderTreeBuilder4.AddAttribute(541, "class", "description mt-2");
			renderTreeBuilder4.AddContent(542, T._("Press anywhere outside the dialog to close it."));
			renderTreeBuilder4.CloseElement();
			renderTreeBuilder4.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
	}

	private void RefreshOverlayWindows()
	{
		try
		{
			OverlayWindows = OverlayHandler.Current.GetWindows();
		}
		catch
		{
		}
		InvokeAsync((Action)StateHasChanged);
	}

	private void ToggleOverlayWindow(string title, bool open)
	{
		OverlayHandler.Current.SetWindowOpen(title, !open);
		RefreshOverlayWindows();
	}

	private static void DkKume(RenderTreeBuilder b, int sira, string ad)
	{
		b.OpenElement(sira, "div");
		b.AddAttribute(sira + 1, "class", "dk-kume");
		b.OpenElement(sira + 2, "b");
		b.AddContent(sira + 3, ad);
		b.CloseElement();
		b.OpenElement(sira + 4, "div");
		b.AddAttribute(sira + 5, "class", "dk-dugmeler");
	}

	private void DkDugme(RenderTreeBuilder b, int sira, string ikon, string ad, string aciklama, bool acik, Action tikla, string? ayar = null, bool test = false)
	{
		b.OpenRegion(sira);
		b.OpenElement(1, "div");
		b.AddAttribute(2, "class", "dk-d" + (acik ? " a" : "") + ((ayar != null && dkCekmece == ayar) ? " acilan" : ""));
		if (ayar != null)
		{
			string anahtar = ayar;
			b.OpenElement(3, "button");
			b.AddAttribute(4, "type", "button");
			b.AddAttribute(5, "class", "dk-rozet");
			b.AddAttribute(6, "aria-label", ad + " ayarları");
			b.AddAttribute(7, "aria-expanded", (dkCekmece == anahtar) ? "true" : "false");
			b.AddAttribute(8, "title", ad + " ayarları");
			b.AddAttribute(9, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				dkCekmece = ((dkCekmece == anahtar) ? null : anahtar);
			}));
			b.AddContent(10, Ikon("<circle cx='12' cy='12' r='3'/><path d='M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z'/>"));
			b.CloseElement();
		}
		b.OpenElement(11, "button");
		b.AddAttribute(12, "type", "button");
		b.AddAttribute(13, "class", "dk-yuv");
		b.AddAttribute(14, "role", "switch");
		b.AddAttribute(15, "aria-checked", acik ? "true" : "false");
		b.AddAttribute(16, "aria-label", ad);
		b.AddAttribute(17, "title", ad + ": " + (test ? "TEST aşamasında, her durumda doğru çalışmayabilir; direksiyonun başında ol. " : "") + aciklama + (acik ? " (açık)" : " (kapalı)"));
		b.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, tikla));
		b.AddContent(19, Ikon(ikon));
		b.CloseElement();
		b.OpenElement(20, "span");
		b.AddAttribute(21, "class", "dk-ad");
		b.AddContent(22, ad);
		b.CloseElement();
		if (test)
		{
			b.OpenElement(23, "span");
			b.AddAttribute(24, "class", "dk-test");
			b.AddAttribute(25, "title", "TEST aşamasında, her durumda doğru çalışmayabilir; direksiyonun başında ol. ".TrimEnd());
			b.AddContent(26, "TEST");
			b.CloseElement();
		}
		b.CloseElement();
		b.CloseRegion();
	}

	private void DkCekmeceAc(RenderTreeBuilder b, int sira, string ikon, string ad, string aciklama)
	{
		b.OpenElement(sira, "div");
		b.AddAttribute(sira + 1, "class", "dk-cekmece");
		b.OpenElement(sira + 2, "div");
		b.AddAttribute(sira + 3, "class", "dk-c-bas");
		b.OpenElement(sira + 4, "span");
		b.AddAttribute(sira + 5, "class", "dk-c-ik");
		b.AddContent(sira + 6, Ikon(ikon));
		b.CloseElement();
		b.AddMarkupContent(sira + 7, "<div><h4>" + WebUtility.HtmlEncode(ad) + "</h4><p>" + WebUtility.HtmlEncode(aciklama) + "</p></div>");
		b.OpenElement(sira + 8, "button");
		b.AddAttribute(sira + 9, "type", "button");
		b.AddAttribute(sira + 10, "class", "dk-kapat");
		b.AddAttribute(sira + 11, "aria-label", "Ayarları kapat");
		b.AddAttribute(sira + 12, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			dkCekmece = null;
		}));
		b.AddContent(sira + 13, "×");
		b.CloseElement();
		b.CloseElement();
	}

	private void DkKaydirici(RenderTreeBuilder b, int sira, string ad, string renk, string iz, float deger, Action<float> yaz)
	{
		int num = (int)MathF.Round(Math.Clamp(deger, 0f, 3f) / 3f * 100f);
		b.OpenRegion(sira);
		b.OpenElement(1, "label");
		b.AddAttribute(2, "class", "dk-kay");
		b.AddMarkupContent(3, "<span class=\"dk-renk\" style=\"background:" + renk + ";box-shadow:0 0 16px " + renk + "\"></span>");
		b.OpenElement(4, "span");
		b.AddAttribute(5, "class", "dk-kay-orta");
		b.AddMarkupContent(6, "<small>" + ad + "</small>");
		b.OpenElement(7, "input");
		b.AddAttribute(8, "type", "range");
		b.AddAttribute(9, "min", "0");
		b.AddAttribute(10, "max", "100");
		b.AddAttribute(11, "step", "1");
		b.AddAttribute(12, "value", num.ToString(CultureInfo.InvariantCulture));
		b.AddAttribute(13, "aria-label", ad + " parlaklığı");
		b.AddAttribute(14, "style", "--p:" + num.ToString(CultureInfo.InvariantCulture) + "%;--iz:" + iz);
		b.AddAttribute(15, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			if (float.TryParse(e.Value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				yaz(result / 100f * 3f);
			}
		}));
		b.CloseElement();
		b.CloseElement();
		b.OpenElement(16, "em");
		b.AddContent(17, "%" + num);
		b.CloseElement();
		b.CloseElement();
		b.CloseRegion();
	}

	private void ToggleUnlimitedSpeed()
	{
		AssistanceSettings current = AssistanceSettings.Current;
		bool flag = !UnlimitedSpeed;
		current.MaximumSpeed = 0f;
		current.EnabledTrafficRules = (flag ? current.EnabledTrafficRules.Where((TrafficRule r) => r != TrafficRule.Speedlimits).ToList() : current.EnabledTrafficRules.Append(TrafficRule.Speedlimits).Distinct().ToList());
		current.Save();
	}

	private void ToggleRoadArrows()
	{
		OverlaySettings settings = OverlaySettingsHandler.Current.GetSettings();
		settings.ShowRoadArrows = !settings.ShowRoadArrows;
		OverlaySettingsHandler.Current.Save();
	}

	private void OkRengi(string? renk)
	{
		if (!string.IsNullOrWhiteSpace(renk))
		{
			OverlaySettingsHandler.Current.GetSettings().RoadArrowColor = renk.ToUpperInvariant();
			OverlaySettingsHandler.Current.Save();
		}
	}

	private static IPlugin? Eklenti(string id)
	{
		return PluginBackend.Current.PluginHandler?.LoadedPlugins.FirstOrDefault((IPlugin p) => p.Info.Id == id);
	}

	private void ToggleEklenti(string id)
	{
		PluginHandler pluginHandler = PluginBackend.Current.PluginHandler;
		IPlugin plugin = Eklenti(id);
		if (pluginHandler != null && plugin != null)
		{
			if (plugin._IsRunning)
			{
				pluginHandler.DisablePlugin(plugin);
			}
			else
			{
				pluginHandler.EnablePlugin(plugin);
			}
		}
	}

	private void ToggleDriveHud()
	{
		OverlaySettings settings = OverlaySettingsHandler.Current.GetSettings();
		settings.ShowDriveHud = !settings.ShowDriveHud;
		OverlaySettingsHandler.Current.Save();
	}

	private void TogglePerformance()
	{
		OverlayHandler.Current.PerformanceVisible = !OverlayHandler.Current.PerformanceVisible;
		RefreshOverlayWindows();
	}

	private static float HizCevir(float ms)
	{
		return ms * (Metrik ? 3.6f : 2.23694f);
	}

	private static string F(double v)
	{
		return v.ToString("0.##", CultureInfo.InvariantCulture);
	}

	private static string Vites(int g)
	{
		if (g <= 0)
		{
			if (g >= 0)
			{
				return "N";
			}
			return $"R{-g}";
		}
		return $"D{g}";
	}

	private static string Sure(float sn)
	{
		TimeSpan timeSpan = TimeSpan.FromSeconds(Math.Max(0f, sn));
		if (timeSpan.TotalHours >= 1.0)
		{
			return $"{(int)timeSpan.TotalHours} sa {timeSpan.Minutes} dk";
		}
		return $"{timeSpan.Minutes} dk";
	}

	private static MarkupString Ikon(string yol)
	{
		return new MarkupString("<svg viewBox='0 0 24 24' width='18' height='18' fill='none' stroke='currentColor' stroke-width='1.8' stroke-linecap='round' stroke-linejoin='round' aria-hidden='true'>" + yol + "</svg>");
	}

	private void TelemetriTik()
	{
		GameTelemetryData tele = Tele;
		string text = $"{OyunBagli}|{ApplicationState.Current.EnableAssists}|{ApplicationState.Current.DrivingMode}|{(int)HizCevir(Math.Abs(tele.truckFloat.speed))}|{(int)tele.truckFloat.speedLimit}|{(int)ApplicationState.Current.DesiredSpeed}|{tele.truckInt.gear}|{(int)(tele.truckFloat.routeDistance / 100f)}|{(int)(tele.truckFloat.routeTime / 60f)}|{(int)(tele.truckFloat.engineRpm / 50f)}|{tele.truckBool.cruiseControl}|{(int)tele.truckFloat.fuel}";
		if (!(text == telemetriImza))
		{
			telemetriImza = text;
			InvokeAsync((Action)StateHasChanged);
		}
	}

	public void Dispose()
	{
		telemetriTimer?.Dispose();
		overlayTimer?.Dispose();
	}

	private void TanitimiKapat()
	{
		tanitimAcik = false;
		WindowSettings.Current.ArcIntroSeen = true;
		WindowSettings.Current.Save();
	}

	private void TanitimdanGit(string yol)
	{
		TanitimiKapat();
		Navigation.NavigateTo(yol);
	}

	private void SelectDrivingMode(DrivingMode mode)
	{
		ApplicationState.Current.DrivingMode = mode;
		StateHasChanged();
	}

	private void ToggleAssists()
	{
		ApplicationState.Current.SetAssistsEnabled(!ApplicationState.Current.EnableAssists);
		StateHasChanged();
	}

	protected override void OnInitialized()
	{
		base.OnInitialized();
		if (!WindowSettings.Current.HasCompletedOnboarding)
		{
			Navigation.NavigateTo("/onboarding", forceLoad: true);
		}
		if (!alreadyChecked)
		{
			Task.Run(() =>
			{
				CheckForUpdates();
			});
			Task.Run(() =>
			{
				LoadNewsArticles();
			});
			alreadyChecked = true;
		}
		overlayTimer = new Timer((object? _) =>
		{
			RefreshOverlayWindows();
		}, null, 0, 2000);
		telemetriTimer = new Timer((object? _) =>
		{
			TelemetriTik();
		}, null, 0, 250);
	}

	private async void LoadNewsArticles()
	{
		Language language = StateSettingsHandler.Current.GetSettings().DisplayLanguage;
		foreach (Article article in NetworkingClient.Current.News.Articles)
		{
			bool flag = article.Content.Contains("plugin update", StringComparison.OrdinalIgnoreCase) || article.Content.Contains("library update", StringComparison.OrdinalIgnoreCase);
			bool flag2 = article.Author.Equals("ETS2LA Team", StringComparison.OrdinalIgnoreCase) || article.Author.Equals("Tumppi066", StringComparison.OrdinalIgnoreCase);
			if (!(!WindowSettings.Current.ShowPluginUpdates & flag) && (!WindowSettings.Current.OnlyFromOfficialUsers | flag2))
			{
				ArticleWrappers.Add(new ArticleWrapper
				{
					Article = article,
					RenderedTitle = Markdown.ToHtml(article.Title ?? string.Empty, Pipeline),
					RenderedContentSummary = Markdown.ToHtml(article.ContentSummary ?? string.Empty, Pipeline),
					RenderedContent = Markdown.ToHtml(article.Content ?? string.Empty, Pipeline)
				});
			}
		}
		InvokeAsync((Action)StateHasChanged);
		if (!WindowSettings.Current.TranslateNews || language.Code == "en")
		{
			return;
		}
		foreach (ArticleWrapper wrapper in ArticleWrappers)
		{
			DynamicTranslationTask titleTranslationTask = new DynamicTranslationTask(wrapper.Article.Title ?? string.Empty, language.Code.Replace("_", "-"));
			DynamicTranslationTask contentSummaryTranslationTask = new DynamicTranslationTask(wrapper.Article.ContentSummary ?? string.Empty, language.Code.Replace("_", "-"));
			DynamicTranslationTask contentTranslationTask = new DynamicTranslationTask(wrapper.Article.Content ?? string.Empty, language.Code.Replace("_", "-"));
			titleTranslationTask.OnTranslationCompleted += (string translatedText) =>
			{
				wrapper.TranslatedTitle = translatedText;
				wrapper.RenderedTitle = Markdown.ToHtml(translatedText, Pipeline);
			};
			contentSummaryTranslationTask.OnTranslationCompleted += (string translatedText) =>
			{
				wrapper.TranslatedContentSummary = translatedText;
				wrapper.RenderedContentSummary = Markdown.ToHtml(translatedText, Pipeline);
			};
			contentTranslationTask.OnTranslationCompleted += (string translatedText) =>
			{
				wrapper.TranslatedContent = translatedText;
				wrapper.RenderedContent = Markdown.ToHtml(translatedText, Pipeline);
			};
			InlineArray3<Task> buffer = default;
			buffer[0] = Task.Run(() => titleTranslationTask.StartTranslationAsync());
			buffer[1] = Task.Run(() => contentSummaryTranslationTask.StartTranslationAsync());
			buffer[2] = Task.Run(() => contentTranslationTask.StartTranslationAsync());
			await Task.WhenAll(buffer);
			InvokeAsync((Action)StateHasChanged);
		}
	}

	private void CheckForUpdates()
	{
	}

	private void OpenInBrowser(string url)
	{
		UserInterfaceUtils.OpenUrl(url);
	}

	private void OnSponsorBadgeLoaded()
	{
		sponsorBadgeLoaded = true;
		sponsorBadgeFailed = false;
	}

	private void OnSponsorBadgeFailed()
	{
		sponsorBadgeLoaded = false;
		sponsorBadgeFailed = true;
	}

	private void OpenSponsorPage()
	{
		UserInterfaceUtils.OpenUrl("https://github.com/sponsors/Tumppi066");
	}
}
