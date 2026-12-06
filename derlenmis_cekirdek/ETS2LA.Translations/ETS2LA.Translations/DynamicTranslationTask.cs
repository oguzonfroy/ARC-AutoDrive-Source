using System;
using System.Threading.Tasks;
using GTranslate.Results;
using GTranslate.Translators;

namespace ETS2LA.Translations;

public class DynamicTranslationTask
{
	private AggregateTranslator translator = new AggregateTranslator(new ITranslator[4]
	{
		new GoogleTranslator(),
		new GoogleTranslator2(),
		new BingTranslator(),
		new YandexTranslator()
	});

	private string result = "";

	public string SourceText { get; private set; } = string.Empty;

	public string TargetLanguage { get; private set; } = string.Empty;

	public event Action<string>? OnTranslationCompleted;

	public DynamicTranslationTask(string sourceText, string targetLanguage)
	{
		SourceText = sourceText;
		TargetLanguage = targetLanguage;
	}

	public async Task StartTranslationAsync()
	{
		try
		{
			ITranslationResult translationResult = await translator.TranslateAsync(SourceText, TargetLanguage);
			result = translationResult.Translation;
			OnTranslationCompleted?.Invoke(translationResult.Translation);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Dynamic translation failed: " + ex.Message);
			result = SourceText;
			OnTranslationCompleted?.Invoke(SourceText);
		}
	}

	public string Translate()
	{
		Task.Run(async () =>
		{
			await StartTranslationAsync();
		});
		return result;
	}
}
