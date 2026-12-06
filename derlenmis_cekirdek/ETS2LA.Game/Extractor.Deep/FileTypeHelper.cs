using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Extractor.Deep;

public static class FileTypeHelper
{
	private static readonly Dictionary<FileType, Func<byte[], bool>> FileTypeCheckers = new Dictionary<FileType, Func<byte[], bool>>
	{
		{
			FileType.Bmp,
			IsBmpFile
		},
		{
			FileType.Dds,
			IsDdsFile
		},
		{
			FileType.OpenExr,
			IsExrFile
		},
		{
			FileType.Fbx,
			IsFbxFile
		},
		{
			FileType.Font,
			IsFontFile
		},
		{
			FileType.Jpeg,
			IsJpegFile
		},
		{
			FileType.Material,
			IsMatFile
		},
		{
			FileType.MayaFile,
			IsMayaFile
		},
		{
			FileType.Ogg,
			IsOggFile
		},
		{
			FileType.Pdn,
			IsPdnFile
		},
		{
			FileType.Pmg,
			IsPmgFile
		},
		{
			FileType.Pmc,
			IsPmcFile
		},
		{
			FileType.Pmd,
			IsPmdFile
		},
		{
			FileType.Pma,
			IsPmaFile
		},
		{
			FileType.Png,
			IsPngFile
		},
		{
			FileType.Psd,
			IsPsdFile
		},
		{
			FileType.Ppd,
			IsPpdFile
		},
		{
			FileType.Rar,
			IsRarFile
		},
		{
			FileType.Sii,
			IsSiiFile
		},
		{
			FileType.SoundBank,
			IsSoundBankFile
		},
		{
			FileType.SoundBankGuids,
			IsSoundBankGuidsFile
		},
		{
			FileType.TgaMask,
			IsTgaFile
		},
		{
			FileType.Tobj,
			IsTobjFile
		},
		{
			FileType.GimpXcf,
			IsXcfFile
		},
		{
			FileType.ZlibBlob,
			IsZlibBlob
		},
		{
			FileType._7z,
			Is7zFile
		},
		{
			FileType.SoundRef,
			IsSoundRefFile
		}
	};

	private const uint MaxPlausiblePmdPieceCount = 5000u;

	public static FileType Infer(byte[] fileBuffer)
	{
		if (fileBuffer.Length == 0)
		{
			return FileType.Unknown;
		}
		foreach (var (result, func2) in FileTypeCheckers)
		{
			if (func2(fileBuffer))
			{
				return result;
			}
		}
		return FileType.Unknown;
	}

	private static bool IsSiiFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 4)
		{
			return false;
		}
		string text = Encoding.UTF8.GetString(fileBuffer[0..4]);
		switch (text)
		{
		default:
			return text.StartsWith("3nK");
		case "SiiN":
		case "\ufeffS":
		case "ScsC":
			return true;
		}
	}

	private static bool IsPdnFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 3)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..3]) == "PDN";
		}
		return false;
	}

	private static bool IsPmgFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[1..4]) == "gmP";
		}
		return false;
	}

	private static bool IsMatFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 10)
		{
			return false;
		}
		string text = Encoding.UTF8.GetString(fileBuffer[0..10]).Trim('\ufeff');
		if (!text.StartsWith("material"))
		{
			return text.StartsWith("effect");
		}
		return true;
	}

	private static bool IsSoundBankFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..4]) == "RIFF";
		}
		return false;
	}

	private static bool IsDdsFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 3)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..3]) == "DDS";
		}
		return false;
	}

	private static bool IsSoundRefFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 10000)
		{
			return false;
		}
		string[] array = Encoding.UTF8.GetString(fileBuffer).Trim(new char[2] { '\ufeff', '\0' }).Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].StartsWith("source="))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsPmdFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 20)
		{
			return false;
		}
		if (BitConverter.ToInt32(fileBuffer.AsSpan().Slice(0, 4)) != 4)
		{
			return false;
		}
		return BitConverter.ToUInt32(fileBuffer.AsSpan().Slice(12, 4)) <= 5000;
	}

	private static bool IsPmaFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 20)
		{
			return false;
		}
		int num = BitConverter.ToInt32(fileBuffer.AsSpan().Slice(0, 4));
		if ((uint)(num - 4) > 1u)
		{
			return false;
		}
		uint num2 = BitConverter.ToUInt32(fileBuffer.AsSpan().Slice(12, 4));
		if (num2 > 5000 || num2 == 0)
		{
			return true;
		}
		return false;
	}

	private static bool IsPmcFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return BitConverter.ToInt32(fileBuffer.AsSpan().Slice(0, 4)) == 6;
		}
		return false;
	}

	private static bool IsTobjFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return BitConverter.ToInt32(fileBuffer.AsSpan().Slice(0, 4)) == 1890650625;
		}
		return false;
	}

	private static bool IsSoundBankGuidsFile(byte[] fileBuffer)
	{
		Guid result;
		if (fileBuffer.Length > 38)
		{
			return Guid.TryParse(Encoding.ASCII.GetString(fileBuffer[0..38]), out result);
		}
		return false;
	}

	private static bool IsFontFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 10)
		{
			return Encoding.UTF8.GetString(fileBuffer[0..10]) == "# SCS Font";
		}
		return false;
	}

	private static bool IsJpegFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 2 && fileBuffer[0] == byte.MaxValue)
		{
			return fileBuffer[1] == 216;
		}
		return false;
	}

	private static bool IsTgaFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 18)
		{
			return Encoding.ASCII.GetString(fileBuffer[^18..^2]) == "TRUEVISION-XFILE";
		}
		return false;
	}

	private static bool IsPngFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 8)
		{
			return false;
		}
		return new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 }.SequenceEqual(fileBuffer[0..8]);
	}

	private static bool IsPsdFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..4]) == "8BPS";
		}
		return false;
	}

	private static bool IsZlibBlob(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 2 && fileBuffer[0] == 120)
		{
			if (fileBuffer[1] != 218 && fileBuffer[1] != 156 && fileBuffer[1] != 94)
			{
				return fileBuffer[1] == 1;
			}
			return true;
		}
		return false;
	}

	private static bool IsPpdFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 4)
		{
			return false;
		}
		int num = BitConverter.ToInt32(fileBuffer.AsSpan().Slice(0, 4));
		if (num >= 21)
		{
			return num <= 24;
		}
		return false;
	}

	private static bool IsMayaFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..4]) == "FOR4";
		}
		return false;
	}

	private static bool IsOggFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..4]) == "OggS";
		}
		return false;
	}

	private static bool IsRarFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 4)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..4]) == "Rar!";
		}
		return false;
	}

	private static bool IsFbxFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 18)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..18]) == "Kaydara FBX Binary";
		}
		return false;
	}

	private static bool IsXcfFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length > 13)
		{
			return Encoding.ASCII.GetString(fileBuffer[0..13]) == "gimp xcf file";
		}
		return false;
	}

	private static bool IsExrFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 4)
		{
			return false;
		}
		return new byte[4] { 118, 47, 49, 1 }.SequenceEqual(fileBuffer[0..4]);
	}

	private static bool IsBmpFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 2)
		{
			return false;
		}
		if (fileBuffer[0] == 66)
		{
			return fileBuffer[1] == 77;
		}
		return false;
	}

	private static bool Is7zFile(byte[] fileBuffer)
	{
		if (fileBuffer.Length < 6)
		{
			return false;
		}
		return new byte[6] { 55, 122, 188, 175, 39, 28 }.SequenceEqual(fileBuffer[0..6]);
	}

	public static FileType PathToFileType(string filePath)
	{
		string text = Path.GetExtension(filePath).ToLowerInvariant();
		if (text == ".dat" && filePath.Contains("glass"))
		{
			return FileType.Sui;
		}
		return ExtensionToFileType(text);
	}

	public static FileType ExtensionToFileType(string extension)
	{
		if (extension.StartsWith(".maa"))
		{
			return FileType.MayaAsciiScene;
		}
		return extension switch
		{
			".7z" => FileType._7z, 
			".bank" => FileType.SoundBank, 
			".bmp" => FileType.Bmp, 
			".dds" => FileType.Dds, 
			".exr" => FileType.OpenExr, 
			".fbx" => FileType.Fbx, 
			".font" => FileType.Font, 
			".fso" => FileType.Fso, 
			".guids" => FileType.SoundBankGuids, 
			".bank.guids" => FileType.SoundBankGuids, 
			".ini" => FileType.Ini, 
			".jpg" => FileType.Jpeg, 
			".mask" => FileType.TgaMask, 
			".mat" => FileType.Material, 
			".ma" => FileType.MayaAsciiScene, 
			".mb" => FileType.MayaBinaryScene, 
			".oga" => FileType.Ogg, 
			".ogg" => FileType.Ogg, 
			".ogv" => FileType.Ogg, 
			".pdn" => FileType.Pdn, 
			".pma" => FileType.Pma, 
			".pmc" => FileType.Pmc, 
			".pmd" => FileType.Pmd, 
			".pmg" => FileType.Pmg, 
			".png" => FileType.Png, 
			".ppd" => FileType.Ppd, 
			".psd" => FileType.Psd, 
			".rar" => FileType.Rar, 
			".rfx" => FileType.Rfx, 
			".rpl" => FileType.Replay, 
			".sbs" => FileType.SubstanceDesignerSource, 
			".sct" => FileType.Sct, 
			".sii" => FileType.Sii, 
			".vso" => FileType.Vso, 
			".xcf" => FileType.GimpXcf, 
			".xrc" => FileType.WxWidgetsResource, 
			".soundref" => FileType.SoundRef, 
			".swatch" => FileType.MayaSwatch, 
			".swatches" => FileType.MayaSwatches, 
			".sui" => FileType.Sui, 
			".svg" => FileType.Svg, 
			".tobj" => FileType.Tobj, 
			".mbd" => FileType.MapRoot, 
			".base" => FileType.MapBase, 
			".aux" => FileType.MapAux, 
			".snd" => FileType.MapSnd, 
			".data" => FileType.MapData, 
			".desc" => FileType.MapDesc, 
			".layer" => FileType.MapLayer, 
			".sbd" => FileType.MapSelection, 
			_ => FileType.Unknown, 
		};
	}

	public static string FileTypeToExtension(FileType fileType)
	{
		return fileType switch
		{
			FileType.SoundBank => ".bank", 
			FileType.Bmp => ".bmp", 
			FileType.Dds => ".dds", 
			FileType.OpenExr => ".exr", 
			FileType.Fbx => ".fbx", 
			FileType.Font => ".font", 
			FileType.Ini => ".ini", 
			FileType.SoundBankGuids => ".bank.guids", 
			FileType.Jpeg => ".jpg", 
			FileType.TgaMask => ".mask", 
			FileType.Material => ".mat", 
			FileType.MayaAsciiScene => ".ma", 
			FileType.MayaBinaryScene => ".mb", 
			FileType.Ogg => ".ogg", 
			FileType.Pdn => ".pdn", 
			FileType.Pma => ".pma", 
			FileType.Pmc => ".pmc", 
			FileType.Pmd => ".pmd", 
			FileType.Pmg => ".pmg", 
			FileType.Png => ".png", 
			FileType.Ppd => ".ppd", 
			FileType.Psd => ".psd", 
			FileType.Rar => ".rar", 
			FileType.Replay => ".rpl", 
			FileType.Rfx => ".rfx", 
			FileType.SubstanceDesignerSource => ".sbs", 
			FileType.Sct => ".sct", 
			FileType.Sii => ".sii", 
			FileType.SoundRef => ".soundref", 
			FileType.Sui => ".sui", 
			FileType.Svg => ".svg", 
			FileType.MayaSwatch => ".swatch", 
			FileType.MayaSwatches => ".swatches", 
			FileType.Tobj => ".tobj", 
			FileType.GimpXcf => ".xcf", 
			FileType.WxWidgetsResource => ".xrc", 
			FileType._7z => ".7z", 
			FileType.MapRoot => ".mbd", 
			FileType.MapBase => ".base", 
			FileType.MapAux => ".aux", 
			FileType.MapSnd => ".snd", 
			FileType.MapData => ".data", 
			FileType.MapDesc => ".desc", 
			FileType.MapLayer => ".layer", 
			FileType.MapSelection => ".sbd", 
			_ => string.Empty, 
		};
	}
}
