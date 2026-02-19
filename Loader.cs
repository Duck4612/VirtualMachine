using System.IO;
using System.Text;

public class Loader
{
    private const int HeaderSize = 12; //bSize (4 bytes) + PC (4 bytes) + loaderAddress (4 bytes)
    public LoadResult ExtractHeader(string filePath, bool verbose)
    {
        if (!File.Exists(filePath))
            return LoadResult.Fail(ErrorCode.FileNotFound);

        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(fs, Encoding.ASCII);

            if (fs.Length < HeaderSize)
                return LoadResult.Fail(ErrorCode.InvalidHeader);

            int bSize = reader.ReadInt32();
            int PC = reader.ReadInt32();
            int loaderAddress = reader.ReadInt32();

            var info = new LoadInfo(bSize, PC, loaderAddress, Path.GetFileName(filePath), verbose);

            return LoadResult.Ok(info);
        }
        catch
        {
            Console.WriteLine("Header extraction failed for " + filePath);
            return LoadResult.Fail(ErrorCode.InvalidFileFormat);
        }
    }

    public void LoadProgram(PCB PCB, Action<int, byte> writeMemory)
    {
        using var fs = new FileStream(PCB.path, FileMode.Open, FileAccess.Read);
        using var reader = new BinaryReader(fs, Encoding.ASCII);

        fs.Seek(HeaderSize, SeekOrigin.Begin);
        for (int i = 0; i < PCB.addressUpperBound - PCB.addressLowerBound + 1; i++)
        {
            writeMemory(PCB.addressLowerBound + i, reader.ReadByte());
        }
    }
}
