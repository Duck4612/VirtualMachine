using System.Drawing;

public class PCB
{
    public static readonly PCB Null = new PCB(-1, 0, 0, 0, "", 0);
    public static PCB[] Array(int size)
    {
        var array = new PCB[size];
        for (int i = 0; i < size; i++)
        {
            array[i] = Null;
        }
        return array;
    }
    public PCB(int PID = -1, int bSize = -1, int PC = -1, int loaderAddress = -1, string path = "", int stackSize = 0)
    {
        this.PID = PID;
        status = ProgramStatus.New;
        registers = new Registers(bSize, PC, loaderAddress, stackSize);
        this.path = path;
    }

    public PCB(int PID, PCB parent, (int lower,int upper) addressBounds)
    {
        this.PID = PID;
        status = ProgramStatus.New;

        this.Parent = parent;
        registers = new Registers(parent.registers, addressBounds.lower);
        registers.PC += 6;
        path = parent.path;
    }
    
    public int PID; // 1 int
    public string path;
    public ProgramStatus status; // 1 int
    public PCB QueuePointer = PCB.Null; // 1 int
    public Registers registers; //R0, R1, R2, R3, R4, R5, SP, FP, SL, Z, SB, PC, BR, IR 14 ints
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


    public override string ToString()
    {
        var pcbString = $"PID: {PID} ";
        pcbString += registers.ToString();
        return pcbString;
    }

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

