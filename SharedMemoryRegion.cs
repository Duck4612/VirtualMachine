
namespace VM
{
    public class SharedMemoryRegion(string key, MemoryRegion region) : MemoryRegion(region.LowerBound, region.UpperBound, region.OwnerPid)
    {
        public string Key { get; } = key;

        public HashSet<int> AttachedPIDs { get; } = [];

        public void Attach(int pid)
        {
            AttachedPIDs.Add(pid);
        }

        public void Detach(int pid)
        {
            AttachedPIDs.Remove(pid);
        }
    }
}
