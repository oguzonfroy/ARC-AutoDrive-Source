using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TruckLib;

namespace Extractor.Zip;

public class ZipReader : IDisposable, IFileSystem
{
	private BinaryReader reader;

	private long endOfCentralDirOffset = -1L;

	private EndOfCentralDirectory eocdRecord;

	public Dictionary<string, CentralDirectoryFileHeader> Entries { get; private set; }

	char IFileSystem.DirectorySeparator
	{
		get
		{
			throw new NotImplementedException();
		}
	}

	private ZipReader()
	{
	}

	public static ZipReader Open(string path)
	{
		ZipReader zipReader = new ZipReader();
		zipReader.reader = new BinaryReader(File.OpenRead(path));
		zipReader.reader.BaseStream.Position = 0L;
		zipReader.endOfCentralDirOffset = BinaryUtils.FindBytesBackwards(zipReader.reader, EndOfCentralDirectory.Signature);
		if (zipReader.endOfCentralDirOffset < 0)
		{
			throw new InvalidDataException("No End Of Central Directory record found - probably not a zip file.");
		}
		zipReader.ReadEndOfCentralDirectoryRecord();
		zipReader.ReadCentralDirectory();
		return zipReader;
	}

	public void GetEntry(CentralDirectoryFileHeader entry, Stream outputStream)
	{
		reader.BaseStream.Position = entry.LocalFileHeaderOffset + 26;
		ushort num = reader.ReadUInt16();
		ushort num2 = reader.ReadUInt16();
		reader.BaseStream.Position += num + num2;
		switch (entry.CompressionMethod)
		{
		case CompressionMethod.Deflate:
			BinaryUtils.CopyStream(new DeflateStream(reader.BaseStream, CompressionMode.Decompress), outputStream, entry.UncompressedSize);
			return;
		case CompressionMethod.None:
			BinaryUtils.CopyStream(reader.BaseStream, outputStream, entry.UncompressedSize);
			return;
		}
		throw new NotSupportedException($"Unsupported compression method {(int)entry.CompressionMethod}.");
	}

	private void ReadEndOfCentralDirectoryRecord()
	{
		reader.BaseStream.Position = endOfCentralDirOffset + EndOfCentralDirectory.Signature.Length;
		eocdRecord = new EndOfCentralDirectory
		{
			DiskNr = reader.ReadUInt16(),
			CentralDirectoryDiskNr = reader.ReadUInt16(),
			DiskEntries = reader.ReadUInt16(),
			TotalEntries = reader.ReadUInt16(),
			CentralDirectorySize = reader.ReadUInt32(),
			CentralDirectoryOffset = reader.ReadUInt32(),
			CommentLength = reader.ReadUInt16()
		};
		eocdRecord.Comment = reader.ReadBytes(eocdRecord.CommentLength);
	}

	private void ReadCentralDirectory()
	{
		reader.BaseStream.Position = eocdRecord.CentralDirectoryOffset;
		Entries = new Dictionary<string, CentralDirectoryFileHeader>();
		while (reader.BaseStream.Position < eocdRecord.CentralDirectoryOffset + eocdRecord.CentralDirectorySize && reader.ReadBytes(4).SequenceEqual(CentralDirectoryFileHeader.Signature))
		{
			CentralDirectoryFileHeader value = new CentralDirectoryFileHeader
			{
				VersionMadeBy = reader.ReadUInt16(),
				VersionNeeded = reader.ReadUInt16(),
				Flags = reader.ReadUInt16(),
				CompressionMethod = (CompressionMethod)reader.ReadUInt16(),
				FileModificationTime = reader.ReadUInt16(),
				FileModificationDate = reader.ReadUInt16(),
				Crc32 = reader.ReadUInt32(),
				CompressedSize = reader.ReadUInt32(),
				UncompressedSize = reader.ReadUInt32(),
				FileNameLength = reader.ReadUInt16(),
				ExtraFieldLength = reader.ReadUInt16(),
				FileCommentLength = reader.ReadUInt16(),
				DiskNr = reader.ReadUInt16(),
				InternalAttribs = reader.ReadUInt16(),
				ExternalAttribs = reader.ReadUInt32(),
				LocalFileHeaderOffset = reader.ReadUInt32()
			};
			value.FileName = Encoding.UTF8.GetString(reader.ReadBytes(value.FileNameLength));
			value.ExtraField = reader.ReadBytes(value.ExtraFieldLength);
			value.FileComment = reader.ReadBytes(value.FileCommentLength);
			Entries.TryAdd(value.FileName, value);
		}
	}

	public void Dispose()
	{
		reader?.Dispose();
		GC.SuppressFinalize(this);
	}

	bool IFileSystem.FileExists(string path)
	{
		PathUtils.RemoveInitialSlash(ref path);
		return Entries.ContainsKey(path);
	}

	bool IFileSystem.DirectoryExists(string path)
	{
		PathUtils.RemoveInitialSlash(ref path);
		if (!path.EndsWith('/'))
		{
			path += "/";
		}
		if (Entries.TryGetValue(path, out var value))
		{
			return value.UncompressedSize == 0;
		}
		return false;
	}

	IList<string> IFileSystem.GetFiles(string path)
	{
		PathUtils.RemoveInitialSlash(ref path);
		return (from x in Entries.Keys
			where x.StartsWith(path) && !x.EndsWith('/')
			select (!x.StartsWith('/')) ? ("/" + x) : x).ToList();
	}

	byte[] IFileSystem.ReadAllBytes(string path)
	{
		PathUtils.RemoveInitialSlash(ref path);
		CentralDirectoryFileHeader entry = Entries[path];
		using MemoryStream memoryStream = new MemoryStream();
		GetEntry(entry, memoryStream);
		return memoryStream.ToArray();
	}

	string IFileSystem.ReadAllText(string path)
	{
		return ((IFileSystem)this).ReadAllText(path, Encoding.UTF8);
	}

	string IFileSystem.ReadAllText(string path, Encoding encoding)
	{
		PathUtils.RemoveInitialSlash(ref path);
		return encoding.GetString(((IFileSystem)this).ReadAllBytes(path));
	}

	Stream IFileSystem.Open(string path)
	{
		PathUtils.RemoveInitialSlash(ref path);
		CentralDirectoryFileHeader entry = Entries[path];
		MemoryStream memoryStream = new MemoryStream();
		GetEntry(entry, memoryStream);
		memoryStream.Position = 0L;
		return memoryStream;
	}

	string IFileSystem.GetParent(string path)
	{
		return PathUtils.GetParent(path);
	}
}
