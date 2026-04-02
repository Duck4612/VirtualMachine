namespace VM
{
    public class ForkHandler : IWaitable
    {
        private readonly Dictionary<PCB, int> waitingParents = [];
        private readonly List<PCB> ReadyToWake = [];
        private readonly Action<PCB> Terminate;
        private readonly Action<PCB> SetToReap;

        public ForkHandler(Action<PCB> terminate, Action<PCB> setToReap)
        {
            Terminate = terminate;
            SetToReap = setToReap;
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
            var child = parent.FirstChild;
            if (parent == PCB.Null || child == PCB.Null)
                return;

            while (child != PCB.Null)
            {
                if (child.IsZombie && (child.PID == pidToWaitFor || pidToWaitFor == -1))
                {
                    child.IsZombie = false;
                    parent.registers[(int)Reg.Z] = child.ExitCode;
                    SetToReap(child);
                    return;
                }

                child = child.NextSibling;
            }

            waitingParents[parent] = pidToWaitFor;
        }

        public void Exit(PCB PCB)
        {
            var parent = PCB.Parent;
            if (parent == PCB.Null)
            {
                //child is orphan

            }
            else if (waitingParents.TryGetValue(parent, out int value) && (value == PCB.PID || value == -1))
            {
                ReadyToWake.Add(parent);
                waitingParents.Remove(parent);
                parent.registers[(int)Reg.Z] = PCB.ExitCode;
            }
            else
            {
                PCB.IsZombie = true;
            }
            Terminate(PCB);
        }


        public static void OrphanizeChildren(PCB parent)
        {
            var child = parent.FirstChild;
            while (child != PCB.Null)
            {
                child.Parent = PCB.Null;
                child = child.NextSibling;
            }
        }

        public static void AddToParentChildList(PCB child)
        {
            var parent = child.Parent;
            if (parent.FirstChild == PCB.Null)
            {
                parent.FirstChild = child;
                return;
            }

            var nextChild = parent.FirstChild;
            while (nextChild.NextSibling != PCB.Null)
            {
                nextChild = nextChild.NextSibling;
            }
            parent.registers.Z = child.PID;
        }
        public static void RemoveFromParentChildList(PCB child)
        {
            var parent = child.Parent;

            if (parent.FirstChild == child)
            {
                parent.FirstChild = child.NextSibling;
                return;
            }

            var current = parent.FirstChild;
            while (current != PCB.Null && current != null)
            {
                if (current.NextSibling == child)
                {
                    current.NextSibling = child.NextSibling;
                    break;
                }
                current = current.NextSibling;
            }
        }
    }
}