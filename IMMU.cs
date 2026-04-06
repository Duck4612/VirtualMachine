namespace VM
{
    public interface IMMU
    {
        int Read(int offset);
        void Write(int offset, int value);
    }
}
