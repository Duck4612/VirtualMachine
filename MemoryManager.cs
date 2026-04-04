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
        private readonly Dictionary<string, SharedMemoryRegion> sharedSegments = [];
        private readonly Dictionary<int, List<SharedMemoryRegion>> processRegions = [];
        private readonly Dictionary<MemorySection, (int start, int end)> protectedSections = new()
        {
            { MemorySection.Fork, (5000, 7999) },
            { MemorySection.SharedMemory, (8000, 9999) }
        };

        public void WriteToMemory(int address, byte value) => memory.Write(address, value);
        public byte ReadFromMemory(int address) => memory.Read(address);
        private string GetString(int address)
        {
            var bytes = new List<byte>();
            byte currentByte;
            while ((currentByte = memory.Read(address++)) != 0)
            {
                bytes.Add(currentByte);
            }
            return System.Text.Encoding.UTF8.GetString([.. bytes]);
        }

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
                    if (!IsValidAddress(r.Address, r.RequestingPID))
                        return KernelResult.Fail();

                    

                    return KernelResult<byte>.Ok(ReadFromMemory(r.Address));
                }
                case ReadString r:
                {
                    if (!IsValidAddress(r.Address, r.RequestingPID))
                        return KernelResult.Fail();

                    var str = GetString(r.Address);
                    return KernelResult<string>.Ok(str);
                    }
                case Write r:
                {
                    if (!IsValidAddress(r.Address, r.RequestingPID))
                        return KernelResult.Fail();

                    WriteToMemory(r.Address, r.Value);
                    return KernelResult.Ok();
                }
                case Alloc r:
                {
                    bool success = AllocateMemory(r.Region);

                    return success
                        ? KernelResult<(int,int)>.Ok(data: (r.Region.LowerBound, r.Region.UpperBound))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1));
                }
                case Copy r:
                {
                    bool success = CopyMemory(r.Source, r.Destination, r.PCB.PID);
                    return success ? KernelResult.Ok() : KernelResult.Fail();
                }
                case Free r:
                {
                    FreeRegion(r.Region);
                    return KernelResult.Ok();
                }
                case AllocForProcess r:
                {                    
                    if (!TryGetRegion(r.Parent.PID, out var region))
                        return KernelResult<(int, int)>.Fail(data: (-1, -1));

                    bool success = AllocateMemoryForFork(region, r.Child.PID, out var newBounds);
                        return success
                        ? KernelResult<(int, int)>.Ok(data: (newBounds.start, newBounds.end))
                        : KernelResult<(int,int)>.Fail(data: (-1,-1));
                }
                case FreeProcessMemory r:
                {
                    FreeRegion(r.PCB.PID);
                    return KernelResult.Ok();
                }
                case CreateSharedRegion r:
                {
                    int start = CreateShared(r.Key, r.Size, r.Owner);
                    return start >= 0 ? KernelResult<int>.Ok(start) : KernelResult<int>.Fail(start);
                }
                case AttachSharedRegion r:
                {
                    bool success = AttachShared(r.Key, r.PCB);
                    return success ? KernelResult.Ok() : KernelResult.Fail();
                }
                case DetachSharedRegion r:
                {
                    DetachShared(r.Key, r.PCB);
                    return KernelResult.Ok();
                }
                case UnlinkSharedRegion r:
                {
                    UnlinkShared(r.Key, r.PCB);
                    return KernelResult.Ok();
                }
                default:
                    return KernelResult.Fail();
            }
        }

        public bool UnderBounds(int address) => address < lowerMemoryBounds;
        public bool OverBounds(int address) => address > upperMemoryBounds;

        private bool IsValidAddress(int address, int pid = 0)
        {
            if (UnderBounds(address) || OverBounds(address))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Address {address} is out of bounds [{lowerMemoryBounds}-{upperMemoryBounds}]", pid));
                return false;
            }
            return true;
        }

        private bool IsValidRange(int lower, int upper, int pid = 0)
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
            foreach (var (start, end) in protectedSections.Values)
            {
                if (IsOverlaping(lower, upper, start, end))
                {
                    kernel.LogError(new ErrorInfo(ErrorCode.ProtectedMemory, kernel.TickCount(), $"Attempted access to protected range [{start}-{end}]", 0));
                    return true;
                }
            }

            return false;
        }

        private void AddRegion(MemoryRegion region)
        {
            ProcessMemoryMap[region.OwnerPid] = region;
        }

        private void FreeRegion(MemoryRegion region) => FreeRegion(region.OwnerPid);

        private void FreeRegion(int pid)
        {
            if (!ProcessMemoryMap.Remove(pid))
            {
                kernel.LogError(new ErrorInfo( ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Attempted to remove non-existent memory region for PID {pid}", pid));
            }
        }

        private void FreeRegion(SharedMemoryRegion region)
        {
            foreach (var pid in region.AttachedPIDs)
            {
                processRegions[pid].Remove(region);
            }
            sharedSegments.Remove(region.Key);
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

            var freeRegion = FindFreeRegion(size, MemorySection.Fork);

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

        private MemoryRegion FindFreeRegion(int size, MemorySection sectionType = MemorySection.General)
        {
            int newRegionStart = sectionType switch
            {
                MemorySection.General => lowerMemoryBounds,
                MemorySection.Fork => protectedSections[sectionType].start,
                MemorySection.SharedMemory => protectedSections[sectionType].start,
                _ => throw new NotSupportedException()
            };

            int sectionUpperBound = sectionType switch
            {
                MemorySection.General => upperMemoryBounds,
                MemorySection.Fork => protectedSections[sectionType].end,
                MemorySection.SharedMemory => protectedSections[sectionType].end,
                _ => throw new NotSupportedException()
            };

            var regionList = sectionType switch
            {
                MemorySection.General => ProcessMemoryMap.Values.OrderBy(r => r.LowerBound),
                MemorySection.Fork => ProcessMemoryMap.Values.OrderBy(r => r.LowerBound),
                MemorySection.SharedMemory => sharedSegments.Values.OrderBy(r => r.LowerBound),
                _ => throw new NotSupportedException()
            };

            foreach (var region in regionList)
            {
                var newRegion = new MemoryRegion(newRegionStart, newRegionStart + size);
                if (newRegion.UpperBound > sectionUpperBound)
                    break;
                if (IsOverlapping(newRegion, region) || IsInProtectedRange(newRegion.LowerBound, newRegion.UpperBound))
                {
                    newRegionStart = region.UpperBound + 1;
                    continue;
                }
                return newRegion;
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

        private int CreateShared(string key, int size, PCB owner)
        {
            if (sharedSegments.ContainsKey(key))
                return -1;

            var region = FindFreeRegion(size);

            if (region.LowerBound == -1)
                return -1;

            region.OwnerPid = owner.PID;

            var shared = new SharedMemoryRegion(key, region);

            shared.AttachedPIDs.Add(owner.PID);
            sharedSegments[key] = shared;

            return shared.LowerBound;
        }

        private bool AttachShared(string key, PCB pcb)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"No shared memory segment found with key '{key}'", pcb.PID));
                return false;
            }

            region.AttachedPIDs.Add(pcb.PID);
            if (!processRegions.TryGetValue(pcb.PID, out List<SharedMemoryRegion>? value))
            {
                value = [];
                processRegions[pcb.PID] = value;
            }

            value.Add(region);

            return true;
        }

        private void DetachShared(string key, PCB pcb)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
                return;

            region.AttachedPIDs.Remove(pcb.PID);
            if (processRegions.TryGetValue(pcb.PID, out var regions))
                regions.Remove(region);
        }

        private void UnlinkShared(string key, PCB pcb)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
                return;

            region.AttachedPIDs.Remove(pcb.PID);
            processRegions[pcb.PID].Remove(region);

            if (region.AttachedPIDs.Count == 0)
            {
                FreeRegion(region);
                sharedSegments.Remove(key);
            }
        }

    }
}
