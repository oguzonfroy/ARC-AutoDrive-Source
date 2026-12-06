using System.Buffers;
using System.CodeDom.Compiler;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.2326")]
internal static class _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__Utilities
{
	internal static readonly TimeSpan s_defaultTimeout = ((AppContext.GetData("REGEX_DEFAULT_MATCH_TIMEOUT") is TimeSpan timeSpan) ? timeSpan : Regex.InfiniteMatchTimeout);

	internal static readonly bool s_hasTimeout = s_defaultTimeout != Regex.InfiniteMatchTimeout;

	internal static readonly SearchValues<string> s_indexOfString_CC45CEE7B2BEFCE202283B7DB306B8355E4A8BF31749BF8E07C0BD1A5AA0FE31 = SearchValues.Create(new ReadOnlySpan<string>("image:"), StringComparison.Ordinal);
}
