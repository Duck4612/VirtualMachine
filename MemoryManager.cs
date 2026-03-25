namespace VM
{
    public class MemoryManager
    {
        private readonly Kernel kernel;
        private readonly MainMemory memory;
        private readonly int lowerMemoryBounds;
        private readonly int upperMemoryBounds;
        private readonly List<(int lowerBound, int upperBound)> UsedMemoryRanges;
        private readonly int childStartRange = 5000;
        private readonly int childEndRange = 7999;
        public MemoryManager(Kernel kernel, MainMemory memory)
        {
            this.kernel = kernel;
            this.memory = memory;
            lowerMemoryBounds = 0;
            upperMemoryBounds = memory.MemorySize - 1;
            UsedMemoryRanges = new();

        }

        public MemoryResult HandleRequest(MemoryRequest request)
        {

        }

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
            kernel.Log(LogCatalog.FreeMemory(lowerBound, upperBound));
            UsedMemoryRanges.Remove((lowerBound, upperBound));
        }

        public bool AllocateMemory(int lowerBound, int upperBound, int PID = 0)
        {
            if (UnderBounds(lowerBound))
            {
                kernel.LogError(ErrorCode.MemoryUnderflow, PID, $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Min: [{lowerMemoryBounds}])");
                return false;
            }

            if (OverBounds(upperBound))
            {
                kernel.LogError(ErrorCode.MemoryOverflow, PID, $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Max: [{upperMemoryBounds}])");
                return false;
            }

            if (lowerBound > upperBound)
            {
                kernel.LogError(ErrorCode.InvalidMemoryRange, PID, $"Invalid Memory Allocation Bounds (Bounds: [{lowerBound}-{upperBound}])");
                return false;
            }

            if (Overlaping(lowerBound, upperBound, childStartRange, childEndRange))
            {
                kernel.LogError(ErrorCode.ProtectedMemory, PID, $"Attempted Memory Allocation to protected bounds (Bounds: [{lowerBound}-{upperBound}] | Protected: [{childStartRange}-{childEndRange}])");
                return false;
            }

            if (MemoryOverlap(lowerBound, upperBound, PID))
            {
                return false;
            }

            kernel.Log(LogCatalog.AllocateMemory(lowerBound, upperBound, PID));
            UsedMemoryRanges.Add((lowerBound, upperBound));
            return true;
        }

        public bool MemoryOverlap(int lowerBound, int upperBound, int PID = 0)
        {
            foreach (var range in UsedMemoryRanges)
            {
                if (Overlaping(lowerBound, upperBound, range.lowerBound, range.upperBound))
                {
                    var errorMessage = $"Attempted Memory Allocation of [{lowerBound}-{upperBound}] overlaps allocated region [{range.lowerBound}-{range.upperBound}]";
                    kernel.LogError(ErrorCode.MemoryOverlap, PID, errorMessage);
                    return true;
                }
            }
            return false;
        }

        private static bool Overlaping(int lower1, int upper1, int lower2, int upper2)
        {
            return (lower1 <= upper2 && lower2 <= upper1);
        }

        public bool AllocateMemoryForFork(PCB parent, out (int start, int end) bounds)
        {
            int start = ForkStartBounds(parent.registers.SL);
            int end = start + parent.registers.SL - 1;
            if (start == -1)
            {
                bounds = (-1, -1);
                return false;
            }

            kernel.Log(LogCatalog.AllocateMemoryFork(start, end, parent.PID));

            UsedMemoryRanges.Add((start, end));
            bounds = (start, end);

            return true;
        }


        private int ForkStartBounds(int size)
        {
            for (int i = childStartRange; i <= childEndRange - size; i++)
            {
                if (!MemoryOverlap(i, i + size))
                {
                    return i;
                }
            }
            return -1;
        }


        public bool CopyMemory((int start, int end) copyFrom, (int start, int end) copyTo, int PID = 0)
        {
            if ((copyFrom.end - copyFrom.start) != (copyTo.end - copyTo.start))
            {
                kernel.LogError(ErrorCode.InvalidMemoryRange, PID, $"Copy from [{copyFrom.start}-{copyFrom.end}] to [{copyTo.start}-{copyTo.end}] requires matching bounds ranges"); //bounds must match in length
                return false;
            }
            kernel.Log(LogCatalog.CopyMemory(copyFrom.start, copyFrom.end, copyTo.start, copyTo.end));

            for (int i = copyFrom.start; i <= copyFrom.end; i++)
            {
                var offset = (copyTo.start - copyFrom.start);
                byte value = ReadFromMemory(i);

                WriteToMemory(i + offset, value);
            }
            return true;
        }
    }
}
