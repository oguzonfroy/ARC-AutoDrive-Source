namespace Extractor.Zip;

public struct EndOfCentralDirectory
{
	public static readonly byte[] Signature = new byte[4] { 80, 75, 5, 6 };

	public ushort DiskNr;

	public ushort CentralDirectoryDiskNr;

	public ushort DiskEntries;

	public ushort TotalEntries;

	public uint CentralDirectorySize;

	public uint CentralDirectoryOffset;

	public ushort CommentLength;

	public byte[] Comment;
}
