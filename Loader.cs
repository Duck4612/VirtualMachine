using System.Text;
namespace VM
{
    public class Loader
    {
        private const int HeaderSize = 12; //bSize (4 bytes) + PC (4 bytes) + loaderAddress (4 bytes)
        public static LoadResult ExtractHeader(string filePath)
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

                var info = new LoadInfo(bSize, PC, loaderAddress, filePath);

                return LoadResult.Ok(info);
            }
            catch
            {
                return LoadResult.Fail(ErrorCode.InvalidFileFormat, $"Header extraction failed for {filePath}");
            }
        }

        public static void LoadPCB(PCB PCB, Action<int, byte> writeMemory)
        {
            LoadProgram(PCB.path, PCB.registers.BR, PCB.registers.SL, writeMemory);
            PCB.path = Path.GetFileName(PCB.path);
        }

        public static void LoadProgram(string path, int baseAddress, int size, Action<int, byte> writeMemory)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(fs, Encoding.ASCII);

            fs.Seek(HeaderSize, SeekOrigin.Begin);
            for (int i = 0; i < size; i++)
            {
                writeMemory(baseAddress + i, reader.ReadByte());
            }
        }
    }
}