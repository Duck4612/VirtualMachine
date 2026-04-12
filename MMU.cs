namespace VM
{
    public class MMU
    {
        public const int PageSize = 128;
        private readonly Dictionary<int,PageTable> pageTables;

        public MMU()
        {
            pageTables = [];
        }
        public int TranslateAddress(int pid, int virtualAddress, MemoryPermissions perm)
        {
            if (!pageTables.TryGetValue(pid, out var table))
                return -1;

            int page = virtualAddress / PageSize;
            int offset = virtualAddress % PageSize;

            var entry = table[page];

            if (!entry.Present)
                throw new Exception("Page fault");

            if (!HasPermission(entry, perm))
                return -1;

            return entry.FrameNumber * PageSize + offset;
        }

        public bool TryGetTable(int pid, out PageTable table)
        {
            if (!pageTables.TryGetValue(pid, out PageTable? result))
            {
                table = new PageTable();
                return false;
            }
            table = result;
            return true;            
        }

        private bool HasPermission(PageTableEntry entry, MemoryPermissions perm)
        {
            return perm switch
            {
                MemoryPermissions.Read => entry.Read,
                MemoryPermissions.Write => entry.Write,
                MemoryPermissions.Execute => entry.Execute,
                _ => false
            };
        }

        public void Add(int pid)
        {
            pageTables[pid] = new PageTable();
        }

        public void Remove(int pid) 
        {
            pageTables.Remove(pid);
        }

        public PageTable this[int index]
        {
            get => pageTables[index];
        }
    }
}