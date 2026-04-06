namespace VM
{
    public class PCBMemoryAccessor : IMMU
    {
        public Func<int, int> read;
        public Action<int, int> write;
        public PCBMemoryAccessor(Func<int,int> read, Action<int,int> write)
        {
            this.read = read;
            this.write = write;
        }
        public int Read(int offset) => read(offset);

        public void Write(int offset, int value) => write(offset, value);
    }
}