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
        private readonly List<MemoryRegion> AllocatedRegions;
        private readonly int childStartRange = 5000;
        private readonly int childEndRange = 7999;
        public MemoryManager(Kernel kernel, MainMemory memory)
        {
            this.kernel = kernel;
            this.memory = memory;
            lowerMemoryBounds = 0;
            upperMemoryBounds = memory.MemorySize - 1;
            AllocatedRegions = [];
        }

        public MemoryResult HandleRequest(MemoryRequest request)
        {
            switch (request.Operation)
            {
                case MemoryOperation.Read:
                {
                    if (!ValidAddress(request.Address))
                        return Fail("Invalid address");

                    byte value = ReadFromMemory(request.Address);
                    return new MemoryResult(true, Value: value);
                }
                case MemoryOperation.Write:
                {
                    if (!ValidAddress(request.Address))
                        return Fail("Invalid address");

                    WriteToMemory(request.Address, request.Value);
                    return new MemoryResult(true);
                }
                case MemoryOperation.Alloc:
                {
                    if (request.Region == null)
                        return Fail("Region required for allocation");

                    bool success = AllocateMemory(request.Region);

                    return new MemoryResult(success, Bounds: success
                        ? (request.Region.LowerBound, request.Region.UpperBound)
                        : null);
                }
                case MemoryOperation.Copy:
                {
                    if (request.Region == null || request.Destination == null)
                        return Fail("Source and destination regions required");

                    bool success = CopyMemory(request.Region, request.Destination, request.PCB.PID);

                    return new MemoryResult(success);
                }
                case MemoryOperation.Free:
                {
                    if (request.Region == null)
                        return Fail("Region required for free");

                    FreeMemory(request.Region);
                    return new MemoryResult(true);
                }
                default:
                    return Fail($"Unknown operation: {request.Operation}");
            }
        }

        private static MemoryResult Fail(string error) =>
            new(false, Error: error);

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
            var logInfo = LogCatalog.FreeMemory(region.LowerBound, region.UpperBound);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
            AllocatedRegions.Remove(region);
        }

        public bool AllocateMemory(MemoryRegion region)
        {
            var lowerBound = region.LowerBound;
            var upperBound = region.UpperBound;
            var PID = region.OwnerPid;

            if (UnderBounds(lowerBound))
            {
                var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Min: [{lowerMemoryBounds}])";
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                return false;
            }

            if (OverBounds(upperBound))
            {
                var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: {lowerBound}-{upperBound} | Max: [{upperMemoryBounds}])";
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                return false;
            }

            if (lowerBound > upperBound)
            {
                var errorMessage = $"Invalid Memory Allocation Bounds (Bounds: [{lowerBound}-{upperBound}])";
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                return false;
            }

            if (Overlaping(lowerBound, upperBound, childStartRange, childEndRange))
            {
                var message = $"Attempted Memory Allocation to protected bounds (Bounds: [{lowerBound}-{upperBound}] | Protected: [{childStartRange}-{childEndRange}])";
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.ProtectedMemory, Timestamp: kernel.TickCount(), Message: message, PID: 0);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                return false;
            }

            if (MemoryOverlap(lowerBound, upperBound, PID))
            {
                return false;
            }

            var logInfo = LogCatalog.AllocateMemory(lowerBound, upperBound, PID);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
            AllocatedRegions.Add(region);
            return true;
        }

        public bool MemoryOverlap(int lowerBound, int upperBound, int PID = 0)
        {
            foreach (var region in AllocatedRegions)
            {
                if (Overlaping(lowerBound, upperBound, region.LowerBound, region.UpperBound))
                {
                    var errorMessage = $"Attempted Memory Allocation of [{lowerBound}-{upperBound}] overlaps allocated region [{region.LowerBound}-{region.UpperBound}]";
                    var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.MemoryOverlap, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID);
                    kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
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

            var logInfo = LogCatalog.AllocateMemoryFork(start, end, parent.PID);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));
            var region = new MemoryRegion(start,end, -1); //FIX THISSSSSSSS************************************ to not have pid of -1 but the childs
            CopyMemory(GetParentRegion(parent), region);
            AllocatedRegions.Add(region);
            bounds = (start, end);

            return true;
        }

        public MemoryRegion GetParentRegion(PCB parent)
        {
            foreach (var region in AllocatedRegions)
            {
                if (region.OwnerPid == parent.PID)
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
                var errorInfo = new ErrorInfo(ErrorCode: ErrorCode.InvalidMemoryRange, Timestamp: kernel.TickCount(), Message: errorMessage, PID: PID);
                kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.LogError, ErrorInfo: errorInfo));
                return false;
            }

            var logInfo = LogCatalog.CopyMemory(copyFrom.LowerBound, copyFrom.UpperBound, copyTo.LowerBound, copyTo.UpperBound);
            kernel.Request(new DiagnosticsRequest(Operation: DiagnosticsOperation.Log, LogInfo: logInfo));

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
