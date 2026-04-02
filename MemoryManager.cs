using System.Buffers;
using System.Net;
using System.Security.Cryptography;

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
                case MemoryRequest.Read r:
                {
                    if (!ValidAddress(r.Address))
                        return KernelResult.Fail("Invalid address");

                    return KernelResult<byte>.Ok(ReadFromMemory(r.Address));
                }
                case MemoryRequest.Write r:
                {
                    if (!ValidAddress(r.Address))
                        return KernelResult.Fail("Invalid address");

                    WriteToMemory(r.Address, r.Value);
                    return KernelResult.Ok();
                }
                case MemoryRequest.Alloc r:
                {
                    bool success = AllocateMemory(r.Region);

                    return success
                        ? KernelResult<(int,int)>.Ok(data: (r.Region.LowerBound, r.Region.UpperBound))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1), error: "Allocation failed");
                }
                case MemoryRequest.Copy r:
                {
                    bool success = CopyMemory(r.Source, r.Destination, r.PCB.PID);
                    return success ? KernelResult.Ok() : KernelResult.Fail("Copy failed");
                }
                case MemoryRequest.Free r:
                {
                    FreeMemory(r.Region);
                    return KernelResult.Ok();
                }
                case MemoryRequest.AllocForProcess r:
                {
                    ProcessMemoryMap.TryGetValue(r.Parent.PID, out var region);
                    
                    if (region == null)
                        return KernelResult<(int, int)>.Fail(data: (-1, -1), error: "No parent memory region found");

                    bool success = AllocateMemoryForFork(region,out var newBounds);
                        return success
                        ? KernelResult<(int, int)>.Ok(data: (newBounds.start, newBounds.end))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1), error: "Allocation failed");
                }
                case MemoryRequest.FreeProcessMemory r:
                {
                    ProcessMemoryMap.TryGetValue(r.PCB.PID, out var region);

                    if (region == null)
                        return KernelResult.Fail("No memory region found");

                    FreeMemory(region);
                    return KernelResult.Ok();
                }
                default:
                    return KernelResult.Fail("Unknown MemoryRequest");
            }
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

        private static bool Overlaping(int lower1, int upper1, int lower2, int upper2)
        {
            return (lower1 <= upper2 && lower2 <= upper1);
        }

        public bool AllocateMemoryForFork(MemoryRegion parentRegion, out (int start, int end) bounds)
        {
            var parentPID = parentRegion.OwnerPid;
            int start = ForkStartBounds(parentRegion.LowerBound);
            int end = start + parentRegion.UpperBound - parentRegion.LowerBound;
            if (start == -1)
            {
                bounds = (-1, -1);
                return false;
            }

            kernel.Log(LogCatalog.AllocateMemoryFork(start, end, parentPID));
            var region = new MemoryRegion(start,end, -1); //FIX THISSSSSSSS************************************ to not have pid of -1 but the childs
            CopyMemory(GetParentRegion(parentPID), region);
            ProcessMemoryMap[region.OwnerPid] = region;
            bounds = (start, end);

            return true;
        }

        public MemoryRegion GetParentRegion(int parentPID)
        {
            foreach (var region in ProcessMemoryMap.Values)
            {
                if (region.OwnerPid == parentPID)
                    return region;
            }
            return new MemoryRegion(-1, -1, -1);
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


        public bool CopyMemory(MemoryRegion copyFrom, MemoryRegion copyTo, int PID = 0)
        {
            if ((copyFrom.UpperBound - copyFrom.LowerBound) != (copyTo.UpperBound - copyTo.LowerBound))
            {
                var errorMessage = $"Copy from [{copyFrom.LowerBound}-{copyFrom.UpperBound}] to [{copyTo.LowerBound}-{copyTo.UpperBound}] requires matching bounds ranges";
                kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID));
                return false;
            }

            kernel.Log(LogCatalog.CopyMemory(copyFrom.LowerBound, copyFrom.UpperBound, copyTo.LowerBound, copyTo.UpperBound));

            for (int i = copyFrom.LowerBound; i <= copyFrom.UpperBound; i++)
            {
                var offset = (copyTo.LowerBound - copyFrom.LowerBound);
                byte value = ReadFromMemory(i);

                WriteToMemory(i + offset, value);
            }
            return true;
        }
    }
}
