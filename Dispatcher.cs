namespace VM
{
    public class Dispatcher(CPU[] CPU)
    {
        private readonly PCB[] loadedPCB = PCB.Array(CPU.Length);
        private readonly CPU[] cpu = CPU;
        public void ContextSwitch(PCB nextPCB, int cpuIndex)
        {
            if (nextPCB == loadedPCB[cpuIndex])
                return;



            if (loadedPCB[cpuIndex] != PCB.Null)
            {
                SaveRegisters(cpuIndex);
            }

            cpu[cpuIndex].LoadContext(nextPCB.registers);
            loadedPCB[cpuIndex] = nextPCB;
        }

        private void SaveRegisters(int cpuIndex)
        {
            loadedPCB[cpuIndex].registers = cpu[cpuIndex].SaveContext();
        }

        public void SaveContextForTerminatingPCB(PCB terminatingPCB)
        {
            for (int i = 0; i < loadedPCB.Length; i++)
            {
                if (loadedPCB[i] == terminatingPCB)
                {
                    SaveRegisters(i);
                    loadedPCB[i] = PCB.Null;
                    return;
                }
            }
        }
    }
}