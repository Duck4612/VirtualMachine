public class PCB //ProcessControlBlock
{
    public static readonly PCB Null = new PCB();
    public PCB(int PID = -1, int bSize = -1, int PC = -1, int loaderAddress = -1, string path = "")
    {
        this.PID = PID;
        status = ProgramStatus.New;
        addressLowerBound = loaderAddress;
        addressUpperBound = loaderAddress + bSize - 1;
        registers = new Registers();
        this.path = path;
        //These are 100% not correct
        //registers.reg[(int)Reg.SP] = addressUpperBound + 1; //stack grows downwards, so SP starts at upper limit + 1
        //registers.reg[(int)Reg.FP] = addressUpperBound + 1; //FP also starts at upper limit + 1
        //registers.reg[(int)Reg.SL] = bSize; //SL starts at lower limit
        //registers.reg[(int)Reg.SB] = loaderAddress; //SB starts at lower limit


        registers.reg[(int)Reg.PC] = PC + loaderAddress;
    }

    public int PID; // 1 int
    public string path;
    public ProgramStatus status; // 1 int

    public PCB PIDQueuePointer = Null; // 1 int
    public int addressLowerBound;
    public int addressUpperBound; // 2 ints (maybe could be bytes?)
    public Registers registers; //R1, R2, R3, R4, R5, SP, FP, SL, Z, SB, PC 11 ints
    public PCB Parent { get; set; } = PCB.Null;
    public PCB FirstChild { get; set; } = PCB.Null;
    public PCB NextSibling { get; set; } = PCB.Null;


    public override bool Equals(object? obj)
    {
        if (obj is PCB other)
            return this.PID == other.PID;

        return false;
    }

    public override int GetHashCode()
    {
        return PID.GetHashCode();
    }

    public static bool operator ==(PCB? left, PCB? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        return left.PID == right.PID;
    }

    public static bool operator !=(PCB? left, PCB? right)
    {
        return !(left == right);
    }
}

