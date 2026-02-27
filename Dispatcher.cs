public class Dispatcher(CPU[] CPU)
{
    private readonly PCB[] loadedPCB = new PCB[CPU.Length];
    private readonly CPU[] cpu = CPU;
    public void ContextSwitch(PCB nextPCB, int cpuIndex)
    {
        if (nextPCB == loadedPCB[cpuIndex])
            return;

        if (loadedPCB[cpuIndex] != PCB.Null)
        {
            loadedPCB[cpuIndex].registers = cpu[cpuIndex].SaveContext();
        }        

        cpu[cpuIndex].LoadContext(nextPCB.registers);
        loadedPCB[cpuIndex] = nextPCB;
    }
}
