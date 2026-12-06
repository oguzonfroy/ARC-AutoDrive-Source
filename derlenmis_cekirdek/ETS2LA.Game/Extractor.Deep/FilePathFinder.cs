using System;
using System.CodeDom.Compiler;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using TruckLib;
using TruckLib.Models;
using TruckLib.Sii;

namespace Extractor.Deep;

internal class FilePathFinder
{
	public static readonly FrozenSet<FileType> IgnorableFileTypes = new HashSet<FileType>
	{
		FileType.Bmp,
		FileType.Dds,
		FileType.Fbx,
		FileType.Fso,
		FileType.GimpXcf,
		FileType.Ini,
		FileType.Jpeg,
		FileType.MapRoot,
		FileType.MapBase,
		FileType.MapAux,
		FileType.MapSnd,
		FileType.MapData,
		FileType.MapDesc,
		FileType.MapLayer,
		FileType.MapSelection,
		FileType.MayaAsciiScene,
		FileType.MayaBinaryScene,
		FileType.MayaFile,
		FileType.MayaSwatch,
		FileType.MayaSwatches,
		FileType.Ogg,
		FileType.OpenExr,
		FileType.Pma,
		FileType.Pmc,
		FileType.Pmg,
		FileType.Png,
		FileType.Ppd,
		FileType.Psd,
		FileType.Rar,
		FileType.Replay,
		FileType.Rfx,
		FileType.Sct,
		FileType.SoundBank,
		FileType.SoundBankGuids,
		FileType.SubstanceDesignerSource,
		FileType.Sui,
		FileType.Svg,
		FileType.TgaMask,
		FileType.Vso,
		FileType.WxWidgetsResource,
		FileType.ZlibBlob
	}.ToFrozenSet();

	private readonly FrozenDictionary<FileType, Func<byte[], string, PotentialPaths>> finders;

	private readonly HashSet<string> visited;

	private readonly HashSet<string> referencedFiles;

	private readonly HashSet<string> dirsToSearchForRelativeTobj;

	private readonly IFileSystem fs;

	private readonly HashSet<string> consumedSuis;

	[GeneratedRegex("image:(.*?),")]
	[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.2326")]
	private static Regex fontImagePathRegex()
	{
		return _003CRegexGenerator_g_003EF62C9E05B127E88F059490F4DDC4AED672E57843B63052C341CF78D2EA71C46C0__fontImagePathRegex_0.Instance;
	}

	public FilePathFinder(IFileSystem fs, HashSet<string> visited, HashSet<string> referencedFiles, HashSet<string> dirsToSearchForRelativeTobj, HashSet<string> consumedSuis)
	{
		this.visited = visited;
		this.dirsToSearchForRelativeTobj = dirsToSearchForRelativeTobj;
		this.referencedFiles = referencedFiles;
		this.fs = fs;
		this.consumedSuis = consumedSuis;
		finders = new Dictionary<FileType, Func<byte[], string, PotentialPaths>>
		{
			{
				FileType.Sii,
				FindPathsInSii
			},
			{
				FileType.SoundRef,
				FindPathsInSoundref
			},
			{
				FileType.Pmd,
				FindPathsInPmd
			},
			{
				FileType.Tobj,
				FindPathsInTobj
			},
			{
				FileType.Material,
				FindPathsInMat
			},
			{
				FileType.Font,
				FindPathsInFont
			}
		}.ToFrozenDictionary();
	}

	public PotentialPaths FindPathsInFile(byte[] fileBuffer, string filePath, FileType fileType)
	{
		if (IgnorableFileTypes.Contains(fileType))
		{
			return new PotentialPaths();
		}
		if (finders.TryGetValue(fileType, out Func<byte[], string, PotentialPaths> value))
		{
			try
			{
				return value(fileBuffer, filePath);
			}
			catch (Exception)
			{
				return new PotentialPaths();
			}
		}
		return new PotentialPaths();
	}

	private PotentialPaths FindPathsInSii(byte[] fileBuffer, string filePath)
	{
		var (potentialPaths, other) = SiiPathFinder.FindPathsInSii(fileBuffer, filePath, fs);
		consumedSuis.UnionWith(other);
		potentialPaths.ExceptWith(visited);
		return potentialPaths;
	}

	private PotentialPaths FindPathsInFont(byte[] fileBuffer, string filePath)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (Match item in fontImagePathRegex().Matches(Encoding.UTF8.GetString(fileBuffer)))
		{
			string value = item.Groups[1].Value;
			potentialPaths.Add(value, visited);
			if (value.EndsWith(".mat"))
			{
				potentialPaths.Add(Path.ChangeExtension(value, ".font"), visited);
			}
		}
		return potentialPaths;
	}

	private PotentialPaths FindPathsInMat(byte[] fileBuffer, string filePath)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		MatFile matFile;
		try
		{
			matFile = MatFile.Load(Encoding.UTF8.GetString(fileBuffer));
		}
		catch (Exception)
		{
			throw;
		}
		foreach (Texture texture in matFile.Textures)
		{
			if (!texture.Attributes.TryGetValue("source", out object value) || !(value is string text))
			{
				continue;
			}
			if (text.StartsWith('/'))
			{
				potentialPaths.Add(text, visited);
			}
			else if (filePath == null)
			{
				foreach (string item in dirsToSearchForRelativeTobj)
				{
					string text2 = item + "/" + text;
					if (fs.FileExists(text2))
					{
						potentialPaths.Add(text2, visited);
					}
				}
			}
			else
			{
				string str = PathUtils.GetParent(filePath) + "/" + text;
				potentialPaths.Add(str, visited);
			}
		}
		return potentialPaths;
	}

	private PotentialPaths FindPathsInTobj(byte[] fileBuffer, string filePath)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		Tobj tobj = Tobj.Load(fileBuffer);
		potentialPaths.Add(tobj.TexturePath);
		referencedFiles.Add(tobj.TexturePath);
		return potentialPaths;
	}

	private PotentialPaths FindPathsInPmd(byte[] fileBuffer, string filePath)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		foreach (Look look in Model.Load(fileBuffer, Array.Empty<byte>()).Looks)
		{
			potentialPaths.UnionWith(look.Materials);
			referencedFiles.UnionWith(look.Materials);
		}
		return potentialPaths;
	}

	private PotentialPaths FindPathsInSoundref(byte[] fileBuffer, string filePath)
	{
		PotentialPaths potentialPaths = new PotentialPaths();
		string[] array = Encoding.UTF8.GetString(fileBuffer).Trim(new char[2] { '\ufeff', '\0' }).Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (text.StartsWith("source="))
			{
				int num = text.IndexOf('"') + 1;
				string str = text.Substring(num, text.IndexOf('#') - num);
				potentialPaths.Add(str, visited);
			}
		}
		return potentialPaths;
	}
}
