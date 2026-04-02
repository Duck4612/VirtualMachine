using static VM.MemoryRequest;

namespace VM
{
    public class MemoryManager
    {
        private readonly Kernel kernel;
        private readonly MainMemory memory;
        private readonly int lowerMemoryBounds;
        private readonly int upperMemoryBounds;
        private readonly Dictionary<int, MemoryRegion> ProcessMemoryMap;
        private readonly int childStartRange = 5000;
        private readonly int childEndRange = 7999;

        public void WriteToMemory(int address, byte value) => memory.Write(address, value);
        public byte ReadFromMemory(int address) => memory.Read(address);

        public MemoryManager(Kernel kernel, MainMemory memory)
        {
            this.kernel = kernel;
            this.memory = memory;
            lowerMemoryBounds = 0;
            upperMemoryBounds = memory.MemorySize - 1;
            ProcessMemoryMap = [];
        }


        public IKernelResult HandleRequest(MemoryRequest request)
        {
            switch (request)
            {
                case Read r:
                {
                    if (!IsValidRange(r.Address, r.Address, 0))
                        return KernelResult.Fail("Invalid address");

                    return KernelResult<byte>.Ok(ReadFromMemory(r.Address));
                }
                case Write r:
                {
                    if (!IsValidRange(r.Address,r.Address,0))
                        return KernelResult.Fail("Invalid address");

                    WriteToMemory(r.Address, r.Value);
                    return KernelResult.Ok();
                }
                case Alloc r:
                {
                    bool success = AllocateMemory(r.Region);

                    return success
                        ? KernelResult<(int,int)>.Ok(data: (r.Region.LowerBound, r.Region.UpperBound))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1), error: "Allocation failed");
                }
                case Copy r:
                {
                    bool success = CopyMemory(r.Source, r.Destination, r.PCB.PID);
                    return success ? KernelResult.Ok() : KernelResult.Fail("Copy failed");
                }
                case Free r:
                {
                    RemoveRegion(r.Region.OwnerPid);
                    return KernelResult.Ok();
                }
                case AllocForProcess r:
                {                    
                    if (!TryGetRegion(r.Parent.PID, out var region))
                        return KernelResult<(int, int)>.Fail(data: (-1, -1), error: "No parent memory region found");

                    bool success = AllocateMemoryForFork(region, r.Child.PID, out var newBounds);
                        return success
                        ? KernelResult<(int, int)>.Ok(data: (newBounds.start, newBounds.end))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1), error: "Allocation failed");
                }
                case FreeProcessMemory r:
                {
                    RemoveRegion(r.PCB.PID);
                    return KernelResult.Ok();
                }
                default:
                    return KernelResult.Fail("Unknown MemoryRequest");
            }
        }

        public bool UnderBounds(int address) => address < lowerMemoryBounds;
        public bool OverBounds(int address) => address > upperMemoryBounds;

        private bool IsValidRange(int lower, int upper, int pid)
        {
            if (lower > upper)
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Invalid range: [{lower}-{upper}]", pid));
                return false;
            }

            if (!IsWithinBounds(lower, upper))
            {
                kernel.LogError(new ErrorInfo( ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Out of bounds: [{lower}-{upper}] | Allowed: [{lowerMemoryBounds}-{upperMemoryBounds}]", pid));
                return false;
            }

            return true;
        }

        private bool IsWithinBounds(int lower, int upper)
        {
            return !UnderBounds(lower) && !OverBounds(upper);
        }

        private bool IsOverlapping(MemoryRegion region)
        {
            return ProcessMemoryMap.Values.Any(existingRegion => IsOverlapping(region, existingRegion));
        }

        private static bool IsOverlapping(MemoryRegion region1, MemoryRegion region2)
        {
            return (region1.LowerBound <= region2.UpperBound && region2.LowerBound <= region1.UpperBound);
        }

        private static bool IsOverlaping(int lower1, int upper1, int lower2, int upper2)
        {
            return (lower1 <= upper2 && lower2 <= upper1);
        }

        private bool IsInProtectedRange(int lower, int upper)
        {
            if (IsOverlaping(lower, upper, childStartRange, childEndRange))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.ProtectedMemory, kernel.TickCount(), $"Attempted access to protected range [{childStartRange}-{childEndRange}]", 0));
                return true;
            }

            return false;
        }

        private void AddRegion(MemoryRegion region)
        {
            ProcessMemoryMap[region.OwnerPid] = region;
        }

        private void RemoveRegion(int pid)
        {
            if (!ProcessMemoryMap.Remove(pid))
            {
                kernel.LogError(new ErrorInfo( ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Attempted to remove non-existent memory region for PID {pid}", pid));
            }
        }

        private bool TryGetRegion(int pid, out MemoryRegion region)
        {
            return ProcessMemoryMap.TryGetValue(pid, out region!);
        }

        private bool AllocateRegion(MemoryRegion region)
        {
            if (!IsValidRange(region.LowerBound, region.UpperBound, region.OwnerPid))
                return false;

            if (IsInProtectedRange(region.LowerBound, region.UpperBound))
                return false;

            if (IsOverlapping(region))
                return false;

            kernel.Log(LogCatalog.AllocateMemory(region.LowerBound, region.UpperBound, region.OwnerPid));

            AddRegion(region);
            return true;
        }

        private bool AllocateForkRegion(MemoryRegion parentRegion, int childPID, out MemoryRegion childRegion)
        {
            int size = parentRegion.UpperBound - parentRegion.LowerBound;

            var freeRegion = FindFreeForkRegion(size);

            if (freeRegion.LowerBound == -1)
            {
                childRegion = freeRegion;
                return false;
            }

            childRegion = new MemoryRegion(freeRegion.LowerBound, freeRegion.UpperBound, childPID);

            return AllocateRegion(childRegion);
        }

        public bool AllocateMemory(MemoryRegion region)
        {
            if (!IsValidRange(region.LowerBound, region.UpperBound, region.OwnerPid))
                return false;

            if (IsInProtectedRange(region.LowerBound, region.UpperBound))
                return false;

            if (IsOverlapping(region))
                return false;

            kernel.Log(LogCatalog.AllocateMemory(region.LowerBound, region.UpperBound, region.OwnerPid));

            ProcessMemoryMap[region.OwnerPid] = region;
            return true;
        }

        public bool AllocateMemoryForFork(MemoryRegion parentRegion, int childPID, out (int start, int end) bounds)
        {
            if (!AllocateForkRegion(parentRegion, childPID, out var childRegion))
            {
                bounds = (-1, -1);
                return false;
            }

            CopyMemory(parentRegion, childRegion, childPID);

            bounds = (childRegion.LowerBound, childRegion.UpperBound);
            return true;
        }

        private MemoryRegion FindFreeForkRegion(int size)
        {
            int i = childStartRange;

            foreach (var region in ProcessMemoryMap.Values.OrderBy(r => r.LowerBound))
            {
                var childRegion = new MemoryRegion(i, i + size, -1);
                if (childRegion.UpperBound > childEndRange)
                    break;
                if (IsOverlapping(childRegion, region))
                {
                    i = region.UpperBound + 1;
                    continue;
                }
                return new MemoryRegion(i, i + size, -1); // PID will be set later
            }

            return new MemoryRegion(-1, -1, -1);
        }

        public bool CopyMemory(MemoryRegion from, MemoryRegion to, int PID = 0)
        {
            int sizeFrom = from.UpperBound - from.LowerBound;
            int sizeTo = to.UpperBound - to.LowerBound;

            if (sizeFrom != sizeTo)
            {
                var errorMessage = $"Copy from [{from.LowerBound}-{from.UpperBound}] to [{to.LowerBound}-{to.UpperBound}] requires matching bounds ranges";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
                return false;
            }

            int offset = to.LowerBound - from.LowerBound;

            for (int i = 0; i <= sizeFrom; i++)
            {
                byte value = ReadFromMemory(from.LowerBound + i);
                WriteToMemory(to.LowerBound + i, value);
            }

            return true;
        }



    }
}


//=========================================================
/*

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

public void FreeMemory(MemoryRegion region)
{
    kernel.Log(LogCatalog.FreeMemory(region.LowerBound, region.UpperBound));
    ProcessMemoryMap.Remove(region.OwnerPid);
}

public bool AllocateMemory(MemoryRegion region)
{
    var lowerBound = region.LowerBound;
    var upperBound = region.UpperBound;
    var PID = region.OwnerPid;

    if (UnderBounds(lowerBound))
    {
        var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Min: [{lowerMemoryBounds}])";
        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
        return false;
    }

    if (OverBounds(upperBound))
    {
        var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Max: [{upperMemoryBounds}])";
        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
        return false;
    }

    if (lowerBound > upperBound)
    {
        var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: [{lowerBound}-{upperBound}])";
        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
        return false;
    }

    if (Overlaping(lowerBound, upperBound, childStartRange, childEndRange))
    {
        var message = $"Attempted Memory Allocation to protected bounds (Bounds: [{lowerBound}-{upperBound}] | Protected: [{childStartRange}-{childEndRange}])";
        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.ProtectedMemory, Timestamp: kernel.TickCount(), Message: message, PID: 0));
        return false;
    }

    if (MemoryOverlap(lowerBound, upperBound, PID))
    {
        return false;
    }

    kernel.Log(LogCatalog.AllocateMemory(lowerBound, upperBound, PID));
    ProcessMemoryMap[region.OwnerPid] = region;
    return true;
}

public bool MemoryOverlap(int lowerBound, int upperBound, int PID = 0)
{
    foreach (var region in ProcessMemoryMap.Values)
    {
        if (Overlaping(lowerBound, upperBound, region.LowerBound, region.UpperBound))
        {
            var errorMessage = $"Attempted Memory Allocation of [{lowerBound}-{upperBound}] overlaps allocated region [{region.LowerBound}-{region.UpperBound}]";
            kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.MemoryOverlap, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
            return true;
        }
    }
    return false;
}

*/