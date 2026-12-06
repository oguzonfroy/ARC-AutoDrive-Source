using System.Collections.Generic;
using System.IO;
using System.Text;
using TruckLib.Models;
using TruckLib.Sii;

namespace Extractor;

internal class PathSubstitution
{
	internal static (bool Modified, byte[] Buffer) SubstitutePathsInTextFormats(byte[] buffer, Dictionary<string, string> substitutions, string extension)
	{
		bool item = false;
		bool flag = extension == ".sii";
		bool flag2 = extension == ".sui" || extension == ".mat";
		if (flag)
		{
			buffer = SiiFile.Decode(buffer);
		}
		if (flag | flag2)
		{
			string text = Encoding.UTF8.GetString(buffer);
			(string Text, bool Modified) tuple = TextUtils.ReplaceRenamedPaths(text, substitutions);
			text = tuple.Text;
			item = tuple.Modified;
			buffer = Encoding.UTF8.GetBytes(text);
		}
		return (Modified: item, Buffer: buffer);
	}

	internal static (bool Modified, byte[] Buffer) SubstitutePathsInTobj(byte[] buffer, Dictionary<string, string> substitutions)
	{
		bool flag = false;
		Tobj tobj = Tobj.Load(buffer);
		if (substitutions.TryGetValue(tobj.TexturePath, out string value))
		{
			tobj.TexturePath = value;
			flag = true;
		}
		if (flag)
		{
			using MemoryStream memoryStream = new MemoryStream();
			using BinaryWriter w = new BinaryWriter(memoryStream);
			tobj.Serialize(w);
			buffer = memoryStream.ToArray();
		}
		return (Modified: flag, Buffer: buffer);
	}
}
