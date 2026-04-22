
using System.Text;

namespace VM
{
    public class SharedMemoryRegion(string key)
    {
        public string Key { get; } = key;

        private HashSet<int> AttachedPIDs { get; } = [];

        public List<int> Frames = [];
        public int RefCount = 0;

        public void Attach(int pid)
        {
            if (AttachedPIDs.Add(pid))
                RefCount++;
        }

        public void Detach(int pid)
        {
            if (AttachedPIDs.Remove(pid))
                RefCount--;
        }

        public string AttachedString()
        {
            var sb = new StringBuilder();
            foreach (int pid in AttachedPIDs)
            {
                sb.Append($"{pid} ");
            }
            return sb.ToString();
        }
    }
}
