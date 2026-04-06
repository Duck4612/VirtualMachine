using System.Text;

namespace VM
{
    public class ProcessQueue
    {
        public string Name { get; }
        public int Head { get; set; } = PCB.Null;
        public int Tail { get; set; } = PCB.Null;
        public int Count { get; set; } = 0;

        private readonly Func<int, int> getNext;
        private readonly Action<int, int> setNext;

        public ProcessQueue(string name, Func<int, int> getNext, Action<int, int> setNext)
        {
            Name = name;
            this.getNext = getNext;
            this.setNext = setNext;
        }

        public int Pop()
        {
            if (Head == PCB.Null)
                return PCB.Null; // Queue is empty
            var popped = Head;
            Remove(popped);
            return popped;
        }

        public int Peek()
        {
            return Head;
        }

        public override string ToString()
        {
            var sb = new StringBuilder($"{Name}Queue: ");

            var current = Head;
            sb.Append(current != PCB.Null ? current.PID : "NULL");
            while (current != PCB.Null)
            {
                sb.Append(" -> ").Append(current.QueuePointer.PID);
                current = current.QueuePointer;
            }
            return sb.ToString();
        }

        public void Push(int PID)
        {

            if (PCB == PCB.Null)
                return; // Don't add null PCB to the queue
            if (Tail == PCB.Null)
            {
                Head = Tail = PCB;
            }
            else
            {
                Tail.QueuePointer = PCB;
                Tail = PCB;
            }

            Tail.QueuePointer = PCB.Null;
        }

        public void Remove(int PID)
        {

            if (PCB == PCB.Null)
                return;

            if (Head == PCB.Null)
                return; // Queue is empty
            if (Head == PCB)
            {
                Head = Head.QueuePointer;
                PCB.QueuePointer = PCB.Null; // Clear the pointer of the removed PCB
                if (Head == PCB.Null)
                    Tail = PCB.Null; // Queue is now empty
                PCB.QueuePointer = PCB.Null;
                return;
            }
            var currentPCB = Head;
            while (currentPCB != PCB.Null)
            {
                if (currentPCB.QueuePointer == PCB)
                {
                    currentPCB.QueuePointer = PCB.QueuePointer;
                    PCB.QueuePointer = PCB.Null; // Clear the pointer of the removed PCB
                    if (Tail == PCB)
                        Tail = currentPCB; // Update tail if needed
                    PCB.QueuePointer = PCB.Null;
                    return;
                }
                currentPCB = currentPCB.QueuePointer;
            }
        }
    }
}