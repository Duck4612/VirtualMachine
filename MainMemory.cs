namespace VM
{
    public class MainMemory(int MemoryLength = 100000)
    {
        private readonly byte[] memory = new byte[MemoryLength];

        public byte Read(int index) => memory[index];
        public void Write(int index, byte Byte) => memory[index] = Byte;

        public int MemorySize { get; } = MemoryLength;

        public void DumpRange(int start, int end)
        {
            for (int i = start; i <= end; i++)
            {
                Console.WriteLine(i + " " + Read(i));
            }
        }
    }
}