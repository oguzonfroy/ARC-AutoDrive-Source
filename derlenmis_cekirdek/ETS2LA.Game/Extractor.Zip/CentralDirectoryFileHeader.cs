namespace Extractor.Zip;

public struct CentralDirectoryFileHeader
{
	public static readonly byte[] Signature = new byte[4] { 80, 75, 1, 2 };

	public ushort VersionMadeBy;

	public ushort VersionNeeded;

	public ushort Flags;

	public CompressionMethod CompressionMethod;

	public ushort FileModificationTime;

	public ushort FileModificationDate;

	public uint Crc32;

	public uint CompressedSize;

	public uint UncompressedSize;

	public ushort FileNameLength;

	public ushort ExtraFieldLength;

	public ushort FileCommentLength;

	public ushort DiskNr;

	public ushort InternalAttribs;

	public uint ExternalAttribs;

	public uint LocalFileHeaderOffset;

	public string FileName;

	public byte[] ExtraField;

	public byte[] FileComment;
}
