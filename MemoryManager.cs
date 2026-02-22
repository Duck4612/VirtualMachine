using System;
using System.Security.Cryptography;

public class MemoryManager
{
    private readonly Kernel kernel;
    private readonly MainMemory memory;
    private readonly int lowerMemoryBounds;
    private readonly int upperMemoryBounds;
    private readonly List<(int lowerBound, int upperBound)> UsedMemoryRanges;
    private readonly int childStartRange = 5000;
    private readonly int childEndRange = 8000;
    public MemoryManager(Kernel kernel, MainMemory memory)
    {
        this.kernel = kernel;
        this.memory = memory;
        lowerMemoryBounds = 0;
        upperMemoryBounds = memory.MemorySize - 1;
        UsedMemoryRanges = new();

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


    public void FreeMemory(int lowerBound, int upperBound)
    {
        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, $"Freed [{lowerBound}-{upperBound}]");
        UsedMemoryRanges.Remove((lowerBound, upperBound));
    }

    public bool AllocateMemory(int lowerBound, int upperBound, int PID = 0)
    {
        if (UnderBounds(lowerBound))
        {
            LogError(ErrorCode.MemoryUnderflow, PID);
            return false;
        }

        if (OverBounds(upperBound))
        {
            LogError(ErrorCode.MemoryOverflow, PID);
            return false;
        }

        if (lowerBound > upperBound)
        {
            LogError(ErrorCode.InvalidMemoryRange, PID);
            return false;
        }

        if (Overlaping(lowerBound, upperBound, childStartRange, childEndRange))
        {
            LogError(ErrorCode.ProtectedMemory, PID);
            return false;
        }

        if (MemoryOverlap(lowerBound, upperBound))
        {
            LogError(ErrorCode.MemoryOverlap, PID);
            return false;
        }

        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, $"Allocated [{lowerBound}-{upperBound}] for PID {PID}");
        UsedMemoryRanges.Add((lowerBound, upperBound));
        return true;
    }

    public bool MemoryOverlap(int lowerBound, int upperBound)
    {
        foreach (var range in UsedMemoryRanges)
        {
            if (Overlaping(lowerBound, upperBound, range.lowerBound, range.upperBound))
            {
                return true;
            }
        }
        return false;
    }

    private bool Overlaping(int lower1, int upper1, int lower2, int upper2)
    {
        return (lower1 <= upper2 && lower2 <= upper1);
    }

    public bool AllocateMemoryForFork(PCB parent, out (int start, int end) bounds)
    {
        int size = parent.Size();
        int start = ForkStartBounds(size);

        if (start == -1)
        {
            bounds = (-1, -1);
            return false;
        }

        int end = start + size - 1;
   
        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, $"Allocated [{start}-{end}] for child of PID {parent.PID}");

        UsedMemoryRanges.Add((start, end));
        bounds = (start, end);

        return true;
    }


    private int ForkStartBounds(int size)
    {
        for (int i  = childStartRange; i < childEndRange; i++)
        {
            if (!MemoryOverlap(i, i + size))
            {
                return i;
            }
        }
        return -1;
    }


    public void CopyMemory((int start, int end) copyFrom, (int start, int end) copyTo)
    {
        if ((copyFrom.end - copyFrom.start) != (copyTo.end - copyTo.start))
        {
            LogError(ErrorCode.InvalidMemoryRange); //bounds must match in length
            return;
        }
        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, $"Copying {copyFrom.start}-{copyFrom.end} to {copyTo.start}-{copyTo.end}");
        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, kernel.MemoryDump(copyFrom.start, copyFrom.end));
        for (int i = copyFrom.start; i <= copyFrom.end; i++)
        {
            var offset = (copyTo.start - copyFrom.start);
            byte value = ReadFromMemory(i);
            //Console.WriteLine($"Copying {value} from {i} to {i+offset}");
            WriteToMemory(i + offset, value);
        }
        kernel.Log(VerboseFlags.Memory, VerboseLevel.Debug, kernel.MemoryDump(copyTo.start, copyTo.end));
    }

}
