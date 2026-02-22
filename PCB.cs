using System.Drawing;

public class PCB //ProcessControlBlock
{
    public static readonly PCB Null = new PCB();

    //main constructor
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

    public PCB(int PID, PCB parent, (int lower,int upper) addressBounds)
    {
        this.PID = PID;
        status = ProgramStatus.New;
        addressLowerBound = addressBounds.lower;
        addressUpperBound = addressBounds.upper;

        this.Parent = parent;
        registers = new Registers(parent.registers);
        registers.reg[(int)Reg.PC] = addressLowerBound + parent.PC() - parent.addressLowerBound;
        registers.reg[(int)Reg.Z] = 0;
        path = parent.path;
    }

    public int PC() => registers.reg[(int)Reg.PC];
    public int Size() => addressUpperBound - addressLowerBound + 1; //converts from pcb stored info to osx header "bSize"
    public int LoaderAddress() => addressLowerBound;    //converts from pcb stored info to osx header "loaderAddress"
    
    public int PID; // 1 int
    public string path;
    public ProgramStatus status; // 1 int
    public PCB QueuePointer = PCB.Null; // 1 int
    public int addressLowerBound;
    public int addressUpperBound; // 2 ints (maybe could be bytes?)
    public Registers registers; //R1, R2, R3, R4, R5, SP, FP, SL, Z, SB, PC 11 ints
    public PCB Parent { get; set; } = PCB.Null;
    public PCB FirstChild { get; set; } = PCB.Null;
    public PCB NextSibling { get; set; } = PCB.Null;
    public int ExitCode { get; set; }
    public bool IsZombie { get; set; } = false;
    public bool IsWaitingForChild { get; set; } = false;

    // Timing
    public int ArrivalTime { get; set; }
    public int StartTime { get; set; } = -1;
    public int CompletionTime { get; set; } = -1;

    // Running statistics
    public int TotalRunTime { get; set; } = 0;
    public int TotalWaitTime { get; set; } = 0;

    // Internal tracking
    public int LastReadyTime { get; set; } = -1;
    public int LastStartRunTime { get; set; } = -1;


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

