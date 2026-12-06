using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.2326")]
internal sealed class _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__uiHtmlPathRegex_1 : Regex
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
				if (num <= inputSpan.Length - 4)
				{
					ReadOnlySpan<char> readOnlySpan = inputSpan.Slice(num);
					int num2;
					for (num2 = 0; num2 < readOnlySpan.Length - 3; num2++)
					{
						int num3 = readOnlySpan.Slice(num2 + 2).IndexOf('c');
						if (num3 < 0)
						{
							break;
						}
						num2 += num3;
						char c;
						if ((((c = readOnlySpan[num2]) == 'f') | (c == 's')) && (((c = readOnlySpan[num2 + 1]) == 'a') | (c == 'r')))
						{
							runtextpos = num + num2;
							return true;
						}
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
				ReadOnlySpan<char> readOnlySpan = inputSpan.Slice(num);
				if (readOnlySpan.IsEmpty)
				{
					UncaptureUntil(0);
					return false;
				}
				switch (readOnlySpan[0])
				{
				case 's':
					if (!readOnlySpan.Slice(1).StartsWith("rc"))
					{
						UncaptureUntil(0);
						return false;
					}
					num += 3;
					readOnlySpan = inputSpan.Slice(num);
					break;
				case 'f':
					if (!readOnlySpan.Slice(1).StartsWith("ace"))
					{
						UncaptureUntil(0);
						return false;
					}
					num += 4;
					readOnlySpan = inputSpan.Slice(num);
					break;
				default:
					UncaptureUntil(0);
					return false;
				}
				if (readOnlySpan.IsEmpty || readOnlySpan[0] != '=')
				{
					UncaptureUntil(0);
					return false;
				}
				num++;
				readOnlySpan = inputSpan.Slice(num);
				num2 = num;
				int i;
				for (i = 0; (uint)i < (uint)readOnlySpan.Length && !char.IsWhiteSpace(readOnlySpan[i]); i++)
				{
				}
				readOnlySpan = readOnlySpan.Slice(i);
				num += i;
				Capture(1, num2, num);
				runtextpos = num;
				Capture(0, start, num);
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

	internal static readonly _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__uiHtmlPathRegex_1 Instance = new _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__uiHtmlPathRegex_1();

	private _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__uiHtmlPathRegex_1()
	{
		pattern = "(?:src|face)=(\\S*)";
		roptions = RegexOptions.None;
		Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_defaultTimeout);
		internalMatchTimeout = _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities.s_defaultTimeout;
		factory = new RunnerFactory();
		capsize = 2;
	}
}
