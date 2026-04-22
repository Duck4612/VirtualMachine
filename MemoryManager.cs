using static VM.MemoryRequest;

namespace VM
{
    public class MemoryManager
    {
        private readonly Kernel kernel;
        private readonly MainMemory memory;
        private readonly Dictionary<string, SharedMemoryRegion> shared = [];
        private readonly HashSet<string> toRelease = [];

        private readonly MMU mmu;
        private readonly FrameAllocator frameAllocator;
        private readonly Dictionary<int, int> PCBFrames = []; // pid → frame

        public MemoryManager(Kernel kernel, MainMemory memory, MMU mmu)
        {
            this.kernel = kernel;
            this.memory = memory;
            this.mmu = mmu;
            frameAllocator = new(memory.MemorySize);
        }

        private void WriteToMemory(int address, byte value) 
        {
            memory.Write(address, value);
        }
        private void WriteIntToMemory(int address, int value)
        {
            memory.Write(address, (byte)(value & 0xFF));
            memory.Write(address + 1, (byte)((value >> 8) & 0xFF));
            memory.Write(address + 2, (byte)((value >> 16) & 0xFF));
            memory.Write(address + 3, (byte)((value >> 24) & 0xFF));
        }
        private byte ReadFromMemory(int address) => memory.Read(address);
        private int ReadIntFromMemory(int address) => memory.Read(address) | (memory.Read(address + 1) << 8) | (memory.Read(address + 2) << 16) | (memory.Read(address + 3) << 24);

        private string GetString(int pid, int virtualAddress)
        {
            var bytes = ReadUntilNull(pid, virtualAddress);
            //Console.WriteLine($"[ReadString] PID={pid} VA={virtualAddress}");
            return System.Text.Encoding.UTF8.GetString([.. bytes]);
        }

        private List<byte> ReadUntilNull(int pid, int virtualAddress)
        {
            var bytes = new List<byte>();

            while (true)
            {
                int physical = Translate(pid, virtualAddress, MemoryPermissions.Read);
                if (physical < 0)
                    break;
                //Console.WriteLine($"  VA {virtualAddress} -> PA {physical}");
                byte b = ReadFromMemory(physical);
                //Console.WriteLine($"  VALUE: {b}");
                if (b == 0)
                    break;

                bytes.Add(b);
                virtualAddress++;
            }

            return bytes;
        }

        public IKernelResult HandleRequest(MemoryRequest request)
        {
            switch (request)
            {
                case Read r:
                {
                    
                    int physical = Translate(r.PID, r.Address, MemoryPermissions.Read);
                    if (physical < 0)
                        return KernelResult<byte>.Fail(0);

                    return KernelResult<byte>.Ok(ReadFromMemory(physical));
                }
                case ReadString r:
                { 
                    return KernelResult<string>.Ok(GetString(r.PID, r.Address));
                }
                case Write r:
                {
                    int physical = Translate(r.PID, r.Address, MemoryPermissions.Write);
                    if (physical < 0)
                        return KernelResult.Fail();

                    WriteToMemory(physical, r.Value);
                    return KernelResult.Ok();
                }
                case AllocPCB r:
                {
                    var accessor = GrantPCBAccess(r.PID);
                    if (accessor == null)
                        return KernelResult<PCBMemoryAccessor?>.Fail(data: null);
                    return KernelResult<PCBMemoryAccessor?>.Ok(data: accessor);
                }
                case Alloc r:
                {
                    int addr = AllocatePages(r.PID, r.Size);
                    return addr < 0 ? KernelResult<int>.Fail(-1) : KernelResult<int>.Ok(0);
                }
                case AllocFork r:
                {
                    if (!mmu.TryGetTable(r.ParentPID, out var parentTable))
                        return KernelResult<int>.Fail(-1);

                    var childTable = GetPageTable(r.PID);

                    foreach (var (page, parentEntry) in parentTable.entries)
                    {
                        if (!parentEntry.Present)
                            continue;

                        int frame = frameAllocator.Allocate();
                        if (frame < 0)
                            return KernelResult<int>.Fail(-1);

                        // Copy memory
                        CopyPage(r.ParentPID, parentEntry.FrameNumber, frame);

                        // Map into child
                        childTable[page] = new PageTableEntry(
                            frame,
                            Present: true,
                            Read: parentEntry.Read,
                            Write: parentEntry.Write,
                            Execute: parentEntry.Execute
                        );

                        kernel.Log(LogCatalog.FrameAllocated(r.PID, frame));
                        kernel.Log(LogCatalog.PageCopied(r.PID, parentEntry.FrameNumber, frame));
                        kernel.Log(LogCatalog.PageMapped(r.PID, page, frame));
                    }

                    return KernelResult<int>.Ok(0); // fork doesn't need to return an address
                }
                case FreeProcessMemory r:
                {
                    FreeProcessMemory(r.PID);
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
                case GetSharedMem r:
                    return KernelResult<Dictionary<string, SharedMemoryRegion>>.Ok(new Dictionary<string, SharedMemoryRegion>(shared));
                default:
                    return KernelResult.Fail();
            }
        }


        //======================== Shared Memory ========================

        public int AllocatePages(int pid, int size)
        {
            int pagesNeeded = (int)Math.Ceiling((double)size / MMU.PageSize);

            var table = GetPageTable(pid);

            int baseVirtualAddress = table.FindFreeVirtualRange(pagesNeeded);

            if (baseVirtualAddress < 0)
                return -1;

            int startPage = baseVirtualAddress / MMU.PageSize;
            var allocatedFrames = frameAllocator.Allocate(pagesNeeded);
            if (allocatedFrames.Length == 0)
                return -1;

            for (int i = 0; i < allocatedFrames.Length; i++)
            {
                kernel.Log(LogCatalog.FrameAllocated(pid, allocatedFrames[i]));
                table[startPage + i] = new PageTableEntry(
                    allocatedFrames[i],
                    Present: true,
                    Read: true,
                    Write: true
                ); 
                kernel.Log(LogCatalog.PageMapped(pid, startPage + i, allocatedFrames[i]));
            }

            return baseVirtualAddress;
        }

        private int Translate(int pid, int virtualAddress, MemoryPermissions perm)
        {
            int physical = mmu.TranslateAddress(pid, virtualAddress, perm);

            if (physical < 0)
            {
                kernel.LogError(new ErrorInfo(ErrorCode.InvalidMemoryRange, kernel.TickCount(), $"Invalid access at VA {virtualAddress}", pid));
            }
            else
            {
                kernel.Log(LogCatalog.AddressTranslated(pid, virtualAddress, physical));
            }

            return physical;
        }

        public PageTable GetPageTable(int pid)
        {
            if (!mmu.TryGetTable(pid, out var _))
                mmu.Add(pid);

            return mmu[pid];
        }

        public void FreeProcessMemory(int pid)
        {
            if (!mmu.TryGetTable(pid, out var table))
                return;


            foreach (var entry in table.entries.Values)
            {
                if (entry.Present)
                {
                    kernel.Log(LogCatalog.FrameFreed(pid, entry.FrameNumber));
                    frameAllocator.Free(entry.FrameNumber);
                }
            }

            if (PCBFrames.TryGetValue(pid, out var frame))
            {
                frameAllocator.Free(frame);
                kernel.Log(LogCatalog.FrameFreed(pid, frame));
            }

            mmu.Remove(pid);
        }

        private void CopyPage(int pid, int fromFrame, int toFrame)
        {
            int fromBase = fromFrame * MMU.PageSize;
            int toBase = toFrame * MMU.PageSize;

            for (int i = 0; i < MMU.PageSize; i++)
            {
                kernel.Log(LogCatalog.PageCopied(pid, fromFrame, toFrame));
                byte value = ReadFromMemory(fromBase + i);
                WriteToMemory(toBase + i, value);
            }
        }

        //======================== Shared Memory ========================

        public int CreateShared(string key, int size, int ownerPid)
        {
            int pages = (int)Math.Ceiling((double)size / MMU.PageSize);

            var region = new SharedMemoryRegion(key);

            kernel.Log(LogCatalog.SharedMemoryCreated(ownerPid, key, size));

            var allocatedFrames = frameAllocator.Allocate(pages);
            if (allocatedFrames.Length == 0)
                return -1;

            for (int i = 0; i < allocatedFrames.Length; i++)    //this is going from i=0 to lenght, but the write to memory 0 should be for each frame not for 0 to length
            {
                region.Frames.Add(allocatedFrames[i]);
                kernel.Log(LogCatalog.FrameAllocated(ownerPid, allocatedFrames[i]));
                for (int j = 0; j < MMU.PageSize; j++)
                {
                    var address = allocatedFrames[i] * MMU.PageSize + j;
                }
            }

            shared[key] = region;

            return AttachShared(key, ownerPid);
        }

        public int AttachShared(string key, int pid)
        {
            if (!shared.TryGetValue(key, out var region))
                return -1;

            var table = GetPageTable(pid);

            int baseAddr = table.FindFreeVirtualRange(region.Frames.Count);
            int startPage = baseAddr / MMU.PageSize;
            kernel.Log(LogCatalog.SharedMemoryAttached(pid, key));
            for (int i = 0; i < region.Frames.Count; i++)
            {
                kernel.Log(LogCatalog.PageMapped(pid, startPage + i, region.Frames[i], shared: true));
                table[startPage + i] = new PageTableEntry(
                    region.Frames[i],
                    Present: true,
                    Read: true,
                    Write: true
                );
            }

            region.Attach(pid);

            return baseAddr;
        }

        private void DetachShared(string key, int PID)
        {
            if (!shared.TryGetValue(key, out var region))
                return;

            region.Detach(PID);
            kernel.Log(LogCatalog.SharedMemoryDetached(PID, key));
            if (toRelease.Contains(key) && region.RefCount == 0)
            {
                kernel.Log(LogCatalog.SharedMemoryUnlinked(PID, key, region.RefCount));
                ReleaseShared(key);
                foreach (var frame in region.Frames)
                {
                    frameAllocator.Free(frame);
                    kernel.Log(LogCatalog.FrameFreed(PID, frame));
                }
            }
        }

        private void UnlinkShared(string key, int PID)
        {
            if (!shared.TryGetValue(key, out var region))
                return;

            toRelease.Add(key);
            DetachShared(key, PID);
        }

        private void ReleaseShared(string key)
        {
            shared.Remove(key);
            toRelease.Remove(key);
        }

        private PCBMemoryAccessor? GrantPCBAccess(int pid)
        {
            var frame = frameAllocator.Allocate();
            if (frame == -1)
                return null;

            kernel.Log(LogCatalog.FrameAllocated(pid, frame));

            int read(int offset)
            {
                int addr = frame * MMU.PageSize + (offset * PCB.bytesPerInt);
                return ReadIntFromMemory(addr);
            }

            void write(int offset, int value)
            {
                int addr = frame * MMU.PageSize + (offset * PCB.bytesPerInt);
                WriteIntToMemory(addr, value);
            }

            PCBFrames[pid] = frame;

            return new PCBMemoryAccessor(read, write);
        }
    }
}
