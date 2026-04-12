namespace VM
{
    public class PageTable
    {
        private const int maxPages = 1024; // arbitrary virtual space

        public Dictionary<int, PageTableEntry> entries; //key is frame #
        public PageTable()
        {
            entries = [];
        }

        public PageTableEntry this[int index]
        {
            get => entries.TryGetValue(index, out PageTableEntry? entry) ? entry : PageTableEntry.NotPresent;
            set => entries[index] = value;
        }

        public int FindFreeVirtualRange(int pagesNeeded)
        {
            for (int start = 0; start < maxPages; start++)
            {
                bool free = true;

                for (int i = 0; i < pagesNeeded; i++)
                {
                    if (entries.TryGetValue(start+i, out var entry) && entry.Present)
                    {
                        free = false;
                        break;
                    }
                }

                if (free)
                    return start * MMU.PageSize;
            }

            return -1;
        }
    }
}