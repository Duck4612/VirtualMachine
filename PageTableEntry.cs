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

        //physical address
        //virtual address
        //valid/invalid bit
        //read bit
        //dirty bit

        public static PageTableEntry NotPresent => new(-1, false);
        public PageTableEntry(int FrameNumber, bool Present, bool Read = false, bool Write = false, bool Execute = false)
        {
            this.FrameNumber = FrameNumber;
            this.Present = Present;
            this.Read = Read;
            this.Write = Write;
            this.Execute = Execute;
        }
    }
}