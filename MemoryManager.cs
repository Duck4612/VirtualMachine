using System;

public class MemoryManager
{
    private readonly Kernel kernel;
    private readonly MainMemory memory;
    private readonly int lowerMemoryBounds;
    private readonly int upperMemoryBounds;
    public MemoryManager(Kernel kernel, MainMemory memory)
    {
        this.kernel = kernel;
        this.memory = memory;
        lowerMemoryBounds = 0;
        upperMemoryBounds = memory.MemorySize - 1;
	}
    private void LogError(ErrorCode errorCode, int PID = 0) => kernel.LogError(errorCode, PID);
    public void WriteToMemory(int address, byte value) => memory.Write(address, value);
    public byte ReadFromMemory(int address) => memory.Read(address);
    public bool UnderBounds(int address) => address < lowerMemoryBounds;
    public bool OverBounds(int address) => address > upperMemoryBounds;
    public bool ValidAddress(int address)
    {
        if (UnderBounds(address))
        {
            //LogError(ErrorCode.MemoryUnderflow);
            return false;
        }
        if (OverBounds(address))
        {
            //LogError(ErrorCode.MemoryOverflow);
            return false;
        }
        return true;
    }

    public bool AllocateMemory(int lowerBound, int upperBound)
    {
        if (UnderBounds(lowerBound) || OverBounds(upperBound) || lowerBound > upperBound)
        {
            return false;
        }
        return true;
    }

    public bool MemoryOverlap(int lowerBound, int upperBound)
    {
        foreach (var PCB in kernel.PCBList())
        {
            if (PCB == PCB.Null) continue;
            if (lowerBound <= PCB.addressUpperBound && upperBound >= PCB.addressLowerBound)
            {
                return true;
            }
        }
        return false;
    }

}
