namespace VM
{
    public class RegisterAccess : IMMU
    {
        public Func<int, int> read;
        public Action<int, int> write;
        public RegisterAccess(Func<int, int> read, Action<int, int> write)
        {
            this.read = read;
            this.write = write;
        }

        public RegisterAccess(IMMU mem, int baseAddress)
        {
            read = (int offset) => mem.Read(baseAddress + offset);
            write = (int offset, int value) => mem.Write(baseAddress + offset, value);
        }

        public int Read(int offset) => read(offset);

        public void Write(int offset, int value) => write(offset, value);
    }
}