using static VM.MemoryRequest;

namespace VM
{
    public class MemoryManager
    {
        private readonly Kernel kernel;
        private readonly MainMemory memory;
        private readonly int lowerMemoryBounds;
        private readonly int upperMemoryBounds;
        private readonly Dictionary<int, MemoryRegion> ProcessMemoryMap = [];
        private readonly Dictionary<int, MemoryRegion> PCBMemoryMap = [];
        private readonly Dictionary<string, SharedMemoryRegion> sharedSegments = [];
        private readonly Dictionary<int, List<SharedMemoryRegion>> processRegions = [];
        private readonly HashSet<SharedMemoryRegion> unlinkedRegions = [];
        private readonly Dictionary<MemorySection, (int start, int end)> protectedSections;

        private (int start, int end, IEnumerable<MemoryRegion> regions) GetSectionInfo(MemorySection section)
        {
            return section switch
            {
                MemorySection.General => (lowerMemoryBounds, upperMemoryBounds, ProcessMemoryMap.Values),
                MemorySection.Fork => (protectedSections[section].start, protectedSections[section].end, ProcessMemoryMap.Values),
                MemorySection.SharedMemory => (protectedSections[section].start, protectedSections[section].end, sharedSegments.Values),
                MemorySection.PCB => (protectedSections[section].start, protectedSections[section].end, PCBMemoryMap.Values),
                _ => throw new NotSupportedException()
            };
        }

        private void WriteToMemory(int address, byte value) => memory.Write(address, value);
        private void WriteIntToMemory(int address, int value)
        {
            memory.Write(address, (byte)(value & 0xFF));
            memory.Write(address + 1, (byte)((value >> 8) & 0xFF));
            memory.Write(address + 2, (byte)((value >> 16) & 0xFF));
            memory.Write(address + 3, (byte)((value >> 24) & 0xFF));
        }
        private byte ReadFromMemory(int address) => memory.Read(address);
        private int ReadIntFromMemory(int address) => memory.Read(address) | (memory.Read(address + 1) << 8) | (memory.Read(address + 2) << 16) | (memory.Read(address + 3) << 24);
        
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
            protectedSections = new()
            {
                { MemorySection.Fork, (5000, 6999) },
                { MemorySection.SharedMemory, (8000, 9999) },
                { MemorySection.PCB, (7000, 7999) }
            };
        }


        public IKernelResult HandleRequest(MemoryRequest request)
        {
            switch (request)
            {
                case Read r:
                {
                    if (!TryValidateAccess(r.Address, r.RequestingPID, MemoryPermissions.Read, out _))
                        return KernelResult<byte>.Fail(0);

                    return KernelResult<byte>.Ok(ReadFromMemory(r.Address));
                }
                case ReadString r:
                {
                    if (!TryValidateAccess(r.Address, r.RequestingPID, MemoryPermissions.Read, out _))
                        return KernelResult<string>.Fail("");

                    return KernelResult<string>.Ok(GetString(r.Address));
                }
                case Write r:
                {
                    if (!TryValidateAccess(r.Address, r.RequestingPID, MemoryPermissions.Read, out _))
                        return KernelResult<string>.Fail("");

                    WriteToMemory(r.Address, r.Value);
                    return KernelResult.Ok();
                }
                case AllocPCB r:
                {
                    var accessor = GrantPCBAccess(r.PID);
                    return KernelResult<PCBMemoryAccessor>.Ok(data: accessor);
                    }
                case Alloc r:
                {
                    int start = AllocateRegion(r.Size, MemorySection.General, r.PID);
                    if (start < 0)
                        return KernelResult<int>.Fail(data: start);
                    return KernelResult<int>.Ok(data: start);
                }
                case AllocFork r:
                {
                    if (!TryGetRegion(r.ParentPID, out var region))
                        return KernelResult<int>.Fail(data: -1);
                    int start = AllocateRegion(r.Size, MemorySection.Fork, r.PID);
                    if (start < 0)
                        return KernelResult<int>.Fail(data: start);
                    CopyMemory(region, start);
                    return KernelResult<int>.Ok(data: start);                        
                }
                case Copy r:
                {
                    CopyMemory(r.Source, r.Destination.LowerBound);
                    return KernelResult.Ok();
                }
                case Free r:
                {
                    FreeRegion(r.Region.OwnerPid);
                    return KernelResult.Ok();
                }
                case FreeProcessMemory r:
                {
                    FreeRegion(r.PID);
                    return KernelResult.Ok();
                }
                case CreateSharedRegion r:
                {
                    int start = CreateShared(r.Key, r.Size, r.Owner);
                    return start >= 0 ? KernelResult<int>.Ok(start) : KernelResult<int>.Fail(start);
                }
                case AttachSharedRegion r:
                {
                    int start = AttachShared(r.Key, r.PID);
                    return start >= 0 ? KernelResult<int>.Ok(start) : KernelResult<int>.Fail(start);
                }
                case DetachSharedRegion r:
                {
                    DetachShared(r.Key, r.PID);
                    return KernelResult.Ok();
                }
                case UnlinkSharedRegion r:
                {
                    UnlinkShared(r.Key, r.PID);
                    return KernelResult.Ok();
                }
                default:
                    return KernelResult.Fail();
            }
        }
        private bool TryValidateAccess(int address, int pid, MemoryPermissions perm, out MemoryRegion? region)
        {
            region = GetRegionForAddress(address, pid);
            if (region == null)
                return false;

            return ValidRegionAccess(region, perm, pid);
        }

        private bool IsBelowBounds(int address) => address < lowerMemoryBounds;
        private bool IsAboveBounds(int address) => address > upperMemoryBounds;

        private static bool RegionContainsAddress(MemoryRegion region, int address) => address >= region.LowerBound && address <= region.UpperBound;

        private PCBMemoryAccessor GrantPCBAccess(int PID)
        {
            var baseAddress = AllocateRegion(PCB.PCBSize, MemorySection.PCB, PID);
            int read(int offset) => ReadIntFromMemory(baseAddress + (offset * PCB.bytesPerInt));
            void write(int offset, int value) => WriteIntToMemory(baseAddress + (offset * PCB.bytesPerInt), value);
            return new PCBMemoryAccessor(read, write);
        }

        private MemoryRegion? GetRegionForAddress(int address, int pid = 0)
        {
            if (IsBelowBounds(address) || IsAboveBounds(address))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Attempted access to invalid memory address [{address}]", pid));
                return null;
            }

            var regionsToCheck = ProcessMemoryMap.Values.Union(sharedSegments.Values);

            return regionsToCheck.FirstOrDefault(region => RegionContainsAddress(region,address));
        }

        private bool ValidRegionAccess(MemoryRegion region, MemoryPermissions action, int actingPID)
        {
            if (!region.Permissions.TryGetValue(actingPID, out var permissions) || !permissions.HasFlag(action))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.PermissionDenied, kernel.TickCount(), $"PID {actingPID} does not have {action} permission for region [{region.LowerBound}-{region.UpperBound}]", actingPID));
                return false;
            }

            ProcessMemoryMap.TryGetValue(region.OwnerPid, out var ownedRegion);
            if (!processRegions.TryGetValue(actingPID, out var sharedRegions))
                sharedRegions = [];

            if (ownedRegion != region && !sharedRegions.Contains(region))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.PermissionDenied, kernel.TickCount(), $"PID {actingPID} does not have access to region [{region.LowerBound}-{region.UpperBound}]", actingPID));
                return false;
            }

            return true;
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

        private void FreeRegion(int PID)
        {
            if (!ProcessMemoryMap.Remove(PID))
            {
                kernel.LogError(new ErrorInfo( ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Attempted to remove non-existent memory region for PID {PID}", PID));
            }
        }

        private bool TryGetRegion(int pid, out MemoryRegion region)
        {
            return ProcessMemoryMap.TryGetValue(pid, out region!);
        }

        private int AllocateRegion(int size, MemorySection sectionType, int regionOwnerPID)
        {
            var region = FindFreeRegion(size, sectionType);
            region.OwnerPid = regionOwnerPID;

            if (region.LowerBound == -1)
                return -1;

            kernel.Log(LogCatalog.AllocateMemory(region.LowerBound, region.UpperBound, sectionType, region.OwnerPid));
            switch (sectionType)
            {
                case MemorySection.General:
                    AddRegion(region);
                    break;
                case MemorySection.Fork:
                    AddRegion(region);
                    break;
                case MemorySection.PCB:
                    PCBMemoryMap[regionOwnerPID] = region;
                    break;
            }   

            return region.LowerBound;
        }

        private MemoryRegion FindFreeRegion(int size, MemorySection sectionType = MemorySection.General)
        {
            var (newRegionStart, sectionUpperBound, regionList) = GetSectionInfo(sectionType);
            foreach (var region in regionList)
            {
                var newRegion = new MemoryRegion(newRegionStart, newRegionStart + size);
                if (newRegion.UpperBound > sectionUpperBound)
                    return new MemoryRegion(-1, -1, -1);

                if (sectionType == MemorySection.General && IsInProtectedRange(newRegion.LowerBound, newRegion.UpperBound))
                {
                    newRegionStart = protectedSections.Values.Select(s => s.end).Max() + 1;
                    continue;
                }

                if (IsOverlapping(newRegion, region))
                {
                    newRegionStart = region.UpperBound + 1;
                    continue;
                }

                return newRegion;
            }

            if (newRegionStart + size > sectionUpperBound)
                return new MemoryRegion(-1, -1, -1);

            return new MemoryRegion(newRegionStart, newRegionStart + size);
        }

        public void CopyMemory(MemoryRegion from, int to)
        {
            for (int i = 0; i < from.Size; i++)
            {
                byte value = ReadFromMemory(from.LowerBound + i);
                WriteToMemory(to + i, value);
            }
        }

        private int CreateShared(string key, int size, int owner)
        {
            if (sharedSegments.ContainsKey(key))
                return -1;

            var region = FindFreeRegion(size, MemorySection.SharedMemory);

            if (region.LowerBound == -1)
                return -1;

            region.OwnerPid = owner;

            var shared = new SharedMemoryRegion(key, region);

            sharedSegments[key] = shared;

            kernel.Log(LogCatalog.SharedMemoryCreated(owner, key, size));

            return shared.LowerBound;
        }

        private int AttachShared(string key, int PID)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"No shared memory segment found with key '{key}'", PID));
                return -1;
            }

            region.AttachedPIDs.Add(PID);
            region.Permissions[PID] = MemoryPermissions.Read | MemoryPermissions.Write;
            if (!processRegions.TryGetValue(PID, out List<SharedMemoryRegion>? value))
            {
                value = [];
                processRegions[PID] = value;
            }

            value.Add(region);

            kernel.Log(LogCatalog.SharedMemoryAttached(PID, key));

            return region.LowerBound;
        }

        private void DetachShared(string key, int PID)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
                return;

            region.AttachedPIDs.Remove(PID);
            if (processRegions.TryGetValue(PID, out var regions))
                regions.Remove(region);

            kernel.Log(LogCatalog.SharedMemoryDetached(PID, key));
            if (unlinkedRegions.Contains(region) && region.AttachedPIDs.Count == 0)
            {
                kernel.Log(LogCatalog.SharedMemoryUnlinked(PID, key, 0));
                sharedSegments.Remove(key);
            }
        }

        private void UnlinkShared(string key, int PID)
        {
            if (!sharedSegments.TryGetValue(key, out var region))
                return;

            region.AttachedPIDs.Remove(PID);
            if (processRegions.TryGetValue(PID, out var regionList))
                regionList.Remove(region);

            var remainingAttached = region.AttachedPIDs.Count;

            kernel.Log(LogCatalog.SharedMemoryUnlinked(PID, key, remainingAttached));
            if (remainingAttached == 0)
            {
                sharedSegments.Remove(key);
            }
            else
            {
                unlinkedRegions.Add(region);
            }
        }
    }
}
