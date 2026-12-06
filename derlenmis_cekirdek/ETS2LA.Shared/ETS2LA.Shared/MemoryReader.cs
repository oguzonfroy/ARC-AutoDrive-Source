using System;
using System.Text;

namespace ETS2LA.Shared;

public class MemoryReader
{
	private byte[] memory;

	public MemoryReader(byte[] memory)
	{
		this.memory = memory;
	}

	public void SetBool(int offset, bool value)
	{
		memory[offset] = (value ? ((byte)1) : ((byte)0));
	}

	public bool ReadBool(int offset)
	{
		return memory[offset] != 0;
	}

	public bool[] ReadBool(int offset, int count)
	{
		bool[] array = new bool[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = memory[offset + i] != 0;
		}
		return array;
	}

	public void ReadBool(int offset, Span<bool> destination)
	{
		for (int i = 0; i < destination.Length; i++)
		{
			destination[i] = memory[offset + i] != 0;
		}
	}

	public int ReadInt(int offset)
	{
		return BitConverter.ToInt32(memory, offset);
	}

	public int[] ReadInt(int offset, int count)
	{
		int[] array = new int[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = BitConverter.ToInt32(memory, offset + i * 4);
		}
		return array;
	}

	public void ReadInt(int offset, Span<int> destination)
	{
		for (int i = 0; i < destination.Length; i++)
		{
			destination[i] = BitConverter.ToInt32(memory, offset + i * 4);
		}
	}

	public short ReadInt16(int offset)
	{
		return BitConverter.ToInt16(memory, offset);
	}

	public short ReadShort(int offset)
	{
		return BitConverter.ToInt16(memory, offset);
	}

	public float ReadFloat(int offset)
	{
		return BitConverter.ToSingle(memory, offset);
	}

	public float[] ReadFloat(int offset, int count)
	{
		float[] array = new float[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = BitConverter.ToSingle(memory, offset + i * 4);
		}
		return array;
	}

	public void ReadFloat(int offset, Span<float> destination)
	{
		for (int i = 0; i < destination.Length; i++)
		{
			destination[i] = BitConverter.ToSingle(memory, offset + i * 4);
		}
	}

	public long ReadLong(int offset)
	{
		return BitConverter.ToInt64(memory, offset);
	}

	public long[] ReadLong(int offset, int count)
	{
		long[] array = new long[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = BitConverter.ToInt64(memory, offset + i * 8);
		}
		return array;
	}

	public ulong ReadLongLong(int offset)
	{
		return BitConverter.ToUInt64(memory, offset);
	}

	public ulong[] ReadLongLong(int offset, int count)
	{
		ulong[] array = new ulong[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = BitConverter.ToUInt64(memory, offset + i * 8);
		}
		return array;
	}

	public string ReadChar(int offset, int count)
	{
		int i;
		for (i = 0; i < count && memory[offset + i] != 0; i++)
		{
		}
		return Encoding.Latin1.GetString(memory, offset, i);
	}

	public string ReadChar(int offset, int count, string? current)
	{
		int i;
		for (i = 0; i < count && memory[offset + i] != 0; i++)
		{
		}
		if (current != null && current.Length == i)
		{
			int j;
			for (j = 0; j < i && current[j] == memory[offset + j]; j++)
			{
			}
			if (j == i)
			{
				return current;
			}
		}
		return Encoding.Latin1.GetString(memory, offset, i);
	}

	public double ReadDouble(int offset)
	{
		return BitConverter.ToDouble(memory, offset);
	}

	public double[] ReadDouble(int offset, int count)
	{
		double[] array = new double[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = BitConverter.ToDouble(memory, offset + i * 8);
		}
		return array;
	}

	public string[] ReadStringArray(int offset, int count, int stringSize)
	{
		string[] array = new string[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = ReadChar(offset + i * stringSize, stringSize);
		}
		return array;
	}
}
