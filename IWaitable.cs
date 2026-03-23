namespace VM
{
    public interface IWaitable
    {
        //must contain some type of structure to keep track of PCBs
        void Add(PCB PCB);
        List<PCB> Poll(int tickCount);
    }
}