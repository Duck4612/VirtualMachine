using System.Text;

namespace VM
{
    public class ProcessQueue
    {
        public string Name { get; }
        public PCB Head { get; set; } = PCB.Null;
        public PCB Tail { get; set; } = PCB.Null;
        public int Count { get; set; } = 0;
        public ProcessQueue(string name)
        {
            Name = name;
        }

        public PCB Pop()
        {
            if (Head == PCB.Null)
                return PCB.Null; // Queue is empty
            var popped = Head;
            Remove(popped);
            return popped;
        }

        public PCB Peek()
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

        public void Push(PCB PCB)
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

        public void Remove(PCB PCB)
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