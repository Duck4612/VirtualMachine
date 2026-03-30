namespace VM
{
    public class MainMemory(int MemoryLength = 100000)
    {
        private readonly byte[] memory = new byte[MemoryLength];

        public byte Read(int index) => memory[index];
        public void Write(int index, byte Byte) => memory[index] = Byte;

        public int MemorySize { get; } = MemoryLength;
    }
}