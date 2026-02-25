using System.IO;
using System.Text;

public class Loader
{
    private const int HeaderSize = 12; //bSize (4 bytes) + PC (4 bytes) + loaderAddress (4 bytes)
    public LoadResult ExtractHeader(string filePath)
    {
        if (!File.Exists(filePath))
            return LoadResult.Fail(ErrorCode.FileNotFound, $"File {filePath} not found");

        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(fs, Encoding.ASCII);

            if (fs.Length < HeaderSize)
                return LoadResult.Fail(ErrorCode.InvalidHeader, $"File length ({fs.Length}) is shorter than OSX File header length ({HeaderSize})");

            int bSize = reader.ReadInt32();
            int PC = reader.ReadInt32();
            int loaderAddress = reader.ReadInt32();

            var info = new LoadInfo(bSize, PC, loaderAddress, Path.GetFileName(filePath));

            return LoadResult.Ok(info);
        }
        catch
        {
            return LoadResult.Fail(ErrorCode.InvalidFileFormat, $"Header extraction failed for {filePath}");
        }
    }

    public void LoadProgram(PCB PCB, Action<int, byte> writeMemory)
    {
        using var fs = new FileStream(PCB.path, FileMode.Open, FileAccess.Read);
        using var reader = new BinaryReader(fs, Encoding.ASCII);

        fs.Seek(HeaderSize, SeekOrigin.Begin);
        for (int i = 0; i < PCB.registers.SL; i++)
        {
            writeMemory(PCB.registers.BR + i, reader.ReadByte());
        }
    }
}
