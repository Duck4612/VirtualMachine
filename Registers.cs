public struct Registers
{
    public Registers()
    {
        reg = [ 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 ];
    }
    public Registers(Registers other)
    {
        reg = new int[other.reg.Length];
        Array.Copy(other.reg, reg, other.reg.Length);
    }


    public int[] reg;
    public const int Length = 12;
}