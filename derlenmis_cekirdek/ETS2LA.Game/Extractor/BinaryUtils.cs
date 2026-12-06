using System;
using System.IO;

namespace Extractor;

public class BinaryUtils
{
	public static long FindBytesBackwards(BinaryReader reader, byte[] pattern)
	{
		byte[] array = new byte[8192];
		long num = ((reader.BaseStream.Length < 8192) ? 0 : (reader.BaseStream.Length - 8192));
		int num2 = pattern.Length - 1;
		long num3 = -1L;
		do
		{
			reader.BaseStream.Position = num;
			reader.Read(array, 0, array.Length);
			for (int num4 = array.Length - 1; num4 >= 0; num4--)
			{
				byte b = array[num4];
				if (pattern[num2] == b)
				{
					num2--;
					if (num2 < 0)
					{
						num3 = num + num4;
						break;
					}
				}
				else
				{
					num2 = pattern.Length - 1;
				}
			}
			num = Math.Max(0L, num - 8192);
		}
		while (num > 0 && num3 < 0);
		return num3;
	}

	public static void CopyStream(Stream input, Stream output, long bytes)
	{
		byte[] array = new byte[32768];
		int num;
		while (bytes > 0 && (num = input.Read(array, 0, Math.Min(array.Length, (int)bytes))) > 0)
		{
			output.Write(array, 0, num);
			bytes -= num;
		}
	}
}
