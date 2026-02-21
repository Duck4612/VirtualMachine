using System;

public class ProcessQueue
{
    public PCB Head { get; set; } = PCB.Null;
    public PCB Tail { get; set; } = PCB.Null;
    public int Count { get; set; } = 0;
    public ProcessQueue()
    {

    }

    public PCB Pop()
    {
        if (Head == PCB.Null)
            return PCB.Null; // Queue is empty
        var popped = Head;
        Remove(popped);
        return popped;
    }

    public void Push(PCB PCB)
    {
        PCB.PIDQueuePointer = PCB.Null;
        if (PCB == PCB.Null)
            return; // Don't add null PCB to the queue
        if (Tail == PCB.Null)
        {
            Head = Tail = PCB;
        }
        else
        {
            Tail.PIDQueuePointer = PCB;
            Tail = PCB;
        }
    }

    public void Remove(PCB PCB)
    {
        
        if (PCB == PCB.Null)
            return;

        if (Head == PCB.Null)
            return; // Queue is empty
        if (Head == PCB)
        {
            Head = Head.PIDQueuePointer;
            PCB.PIDQueuePointer = PCB.Null; // Clear the pointer of the removed PCB
            if (Head == PCB.Null)
                Tail = PCB.Null; // Queue is now empty
            PCB.PIDQueuePointer = PCB.Null;
            return;
        }
        var currentPCB = Head;
        while (currentPCB != PCB.Null)
        {
            if (currentPCB.PIDQueuePointer == PCB)
            {
                currentPCB.PIDQueuePointer = PCB.PIDQueuePointer;
                PCB.PIDQueuePointer = PCB.Null; // Clear the pointer of the removed PCB
                if (Tail == PCB)
                    Tail = currentPCB; // Update tail if needed
                PCB.PIDQueuePointer = PCB.Null;
                return;
            }
            currentPCB = currentPCB.PIDQueuePointer;
        }
    }
}
