using System.Text;

namespace VM
{
    public class ProcessQueue
    {
        public string Name { get; }
        public int Head { get; set; } = PCB.NullPID;
        public int Tail { get; set; } = PCB.NullPID;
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
                return PCB.NullPID; // Queue is empty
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
            sb.Append(current != PCB.Null ? current : "NULL");
            while (current != PCB.Null)
            {
                current = getNext(current);
                sb.Append(" -> ").Append(current);
            }
            return sb.ToString();
        }

        public void Push(int PID)
        {

            if (PID == PCB.Null)
                return; // Don't add null PCB to the queue
            if (Tail == PCB.Null)
            {
                Head = Tail = PID;
            }
            else
            {
                setNext(Tail,PID);
                Tail = PID;
            }

            setNext(Tail,PCB.NullPID);
        }

        public void Remove(int PID)
        {

            if (PID == PCB.Null)
                return;

            if (Head == PCB.Null)
                return; // Queue is empty
            if (Head == PID)
            {
                Head = getNext(Head);
                setNext(PID,PCB.NullPID); // Clear the pointer of the removed PCB
                if (Head == PCB.Null)
                    Tail = PCB.NullPID; // Queue is now empty
                return;
            }
            var current = Head;
            while (current != PCB.Null)
            {
                if (getNext(current) == PID)
                {
                    setNext(current, getNext(PID));
                    setNext(PID,PCB.NullPID); // Clear the pointer of the removed PCB
                    if (Tail == PID)
                        Tail = current; // Update tail if needed
                    return;
                }
                current = getNext(current);
            }
        }
    }
}