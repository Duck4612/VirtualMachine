namespace VM
{
    public class MemoryRegion
    {
        public int LowerBound { get; }
        public int UpperBound { get; }

        public int OwnerPid { get; set; }
        public Dictionary<int, MemoryPermissions> Permissions { get; set; }

        public int Size => UpperBound - LowerBound + 1;

        public MemoryRegion(int lower, int upper, int ownerPid = 0)
        {
            LowerBound = lower;
            UpperBound = upper;
            OwnerPid = ownerPid;
            Permissions = new() { [ownerPid] = MemoryPermissions.Read | MemoryPermissions.Write | MemoryPermissions.Execute };
        }
    }
}