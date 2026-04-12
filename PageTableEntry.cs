namespace VM
{
    public class PageTableEntry
    {
        public int FrameNumber;
        public bool Present;
        public MemoryPermissions Permissions;
        public bool Read;
        public bool Write;
        public bool Execute;
        public static PageTableEntry NotPresent => new PageTableEntry(-1, false);
        public PageTableEntry(int frameNumber, bool Present, bool Read = false, bool Write = false, bool Execute = false)
        {
            this.FrameNumber = frameNumber;
            this.Present = Present;
            this.Read = Read;
            this.Write = Write;
            this.Execute = Execute;
        }
    }
}