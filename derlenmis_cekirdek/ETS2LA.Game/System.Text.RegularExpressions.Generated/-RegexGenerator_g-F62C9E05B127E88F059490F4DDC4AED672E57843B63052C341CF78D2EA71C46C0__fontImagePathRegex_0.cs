using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.2326")]
internal sealed class _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__fontImagePathRegex_0 : Regex
{
	private sealed class RunnerFactory : RegexRunnerFactory
	{
		private sealed class Runner : RegexRunner
		{
			protected override void Scan(ReadOnlySpan<char> inputSpan)
			{
				while (TryFindNextPossibleStartingPosition(inputSpan) && !TryMatchAtCurrentPosition(inputSpan) && runtextpos != inputSpan.Length)
				{
					runtextpos++;
					if (_003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_hasTimeout)
					{
						CheckTimeout();
					}
				}
			}

			private bool TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)
			{
				int num = runtextpos;
				if (num <= inputSpan.Length - 7)
				{
					int num2 = inputSpan.Slice(num).IndexOfAny(_003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_indexOfString_CC45CEE7B2BEFCE202283B7DB306B8355E4A8BF31749BF8E07C0BD1A5AA0FE31);
					if (num2 >= 0)
					{
						runtextpos = num + num2;
						return true;
					}
				}
				runtextpos = inputSpan.Length;
				return false;
			}

			private bool TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)
			{
				int num = runtextpos;
				int start = num;
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				ReadOnlySpan<char> span = inputSpan.Slice(num);
				if (!span.StartsWith("image:"))
				{
					UncaptureUntil(0);
					return false;
				}
				num += 6;
				span = inputSpan.Slice(num);
				num2 = num;
				num4 = num;
				while (true)
				{
					num3 = Crawlpos();
					Capture(1, num2, num);
					if (!span.IsEmpty && span[0] == ',')
					{
						break;
					}
					UncaptureUntil(num3);
					if (_003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_hasTimeout)
					{
						CheckTimeout();
					}
					num = num4;
					span = inputSpan.Slice(num);
					if (span.IsEmpty || span[0] == '\n')
					{
						UncaptureUntil(0);
						return false;
					}
					num++;
					span = inputSpan.Slice(num);
					num4 = span.IndexOfAny('\n', ',');
					if ((uint)num4 >= (uint)span.Length || span[num4] == '\n')
					{
						UncaptureUntil(0);
						return false;
					}
					num += num4;
					span = inputSpan.Slice(num);
					num4 = num;
				}
				Capture(0, start, runtextpos = num + 1);
				return true;
				[MethodImpl(MethodImplOptions.AggressiveInlining)]
				void UncaptureUntil(int capturePosition)
				{
					while (Crawlpos() > capturePosition)
					{
						Uncapture();
					}
				}
			}
		}

		protected override RegexRunner CreateInstance()
		{
			return new Runner();
		}
	}

	internal static readonly _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__fontImagePathRegex_0 Instance = new _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__fontImagePathRegex_0();

	private _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__fontImagePathRegex_0()
	{
		pattern = "image:(.*?),";
		roptions = RegexOptions.None;
		Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_defaultTimeout);
		internalMatchTimeout = _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_defaultTimeout;
		factory = new RunnerFactory();
		capsize = 2;
	}
}
