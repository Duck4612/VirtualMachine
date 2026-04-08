namespace VM
{
    public class ForkHandler : IWaitable
    {
        private readonly Dictionary<PCB, int> waitingParents = [];
        private readonly List<PCB> ReadyToWake = [];
        private readonly Action<PCB> Terminate;
        private readonly Action<PCB> Zombify;
        private readonly Func<int, PCB?> GetPCB;

        public ForkHandler(Action<PCB> terminate, Action<PCB> zombify, Func<int, PCB?> getPCB)
        {
            Terminate = terminate;
            Zombify = zombify;
            GetPCB = getPCB;
        }

        public List<PCB> Poll(int tickCount)
        {
            var readyPCBs = new List<PCB>(ReadyToWake);
            ReadyToWake.Clear();
            return readyPCBs;
        }


        public void Add(PCB parent) => Add(parent, -1);
        public void Add(PCB parent, int pidToWaitFor = -1)
        {
            var childPID = parent.FirstChildPID;
            if (parent.PID == PCB.Null || childPID == PCB.Null)
                return;

            var child = GetPCB(childPID);
            while (child != null)
            {
                var validExitPIDs = new int[2] { child.PID, -1 };
                if (child.Status == ProgramStatus.Zombie && validExitPIDs.Contains(pidToWaitFor))
                {
                    Terminate(child);
                    return;
                }

                child = GetPCB(child.NextSiblingPID);
            }

            waitingParents[parent] = pidToWaitFor;
        }

        public void Exit(PCB PCB)
        {
            var parent = GetPCB(PCB.ParentPID);
            var validExitPIDs = new int[2] { PCB.PID, -1 };
            if (parent == null)
            {
                //child is orphan
                Terminate(PCB);
            }
            else if (waitingParents.TryGetValue(parent, out int value) && validExitPIDs.Contains(value))
            {
                ReadyToWake.Add(parent);
                waitingParents.Remove(parent);
                Terminate(PCB);
            }
            else
            {
                Zombify(PCB);
            }
        }


        public void OrphanizeChildren(PCB parent)
        {
            var child = GetPCB(parent.FirstChildPID);
            while (child != null)
            {
                child.ParentPID = PCB.NullPID;
                child = GetPCB(child.NextSiblingPID);
            }
        }

        public void AddToParentChildList(PCB child)
        {
            var parent = GetPCB(child.ParentPID);
            if (parent == null)
                return;

            if (parent.FirstChildPID == PCB.Null)
            {
                parent.FirstChildPID = child.PID;
                return;
            }

            var nextChild = GetPCB(parent.FirstChildPID)!;
            while (nextChild.NextSiblingPID != PCB.Null)
            {
                nextChild = GetPCB(nextChild.NextSiblingPID)!;
            }
            nextChild.NextSiblingPID = child.PID;
            parent.registers.Z = child.PID;
        }

        public void RemoveFromParentChildList(PCB child)
        {
            var parent = GetPCB(child.ParentPID);
            if (parent == null)
                return;

            if (parent.FirstChildPID == child.PID)
            {
                parent.FirstChildPID = child.NextSiblingPID;
                return;
            }

            var current = parent.FirstChildPID;
            while (current != PCB.Null)
            {
                var currentPCB = GetPCB(current)!;
                if (currentPCB.NextSiblingPID == child.PID)
                {
                    currentPCB.NextSiblingPID = child.NextSiblingPID;
                    break;
                }
                current = currentPCB.NextSiblingPID;
            }
        }
    }
}