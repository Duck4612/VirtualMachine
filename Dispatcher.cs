namespace VM
{
    public class Dispatcher(CPU[] CPU, Action<PCB> SetRunning, Action<PCB, int> RecordTimeslice)
    {
        private readonly PCB[] loadedPCB = PCB.Array(CPU.Length);
        private readonly Action<PCB, int> RecordTimeslice = RecordTimeslice;
        private readonly CPU[] cpu = CPU;
        private readonly Action<PCB> SetRunning = SetRunning;
        public void ContextSwitch(PCB nextPCB, int cpuIndex)
        {
            if (nextPCB == loadedPCB[cpuIndex])
                return;

            if (loadedPCB[cpuIndex] != PCB.Null)
            {
                SaveRegisters(cpuIndex);

            }

            if (nextPCB != PCB.Null)
            {
                SetRunning(nextPCB);
                cpu[cpuIndex].LoadContext(nextPCB.registers);
            }

            loadedPCB[cpuIndex] = nextPCB;
        }

        private void SaveRegisters(int cpuIndex)
        {
            RecordTimeslice(loadedPCB[cpuIndex], cpuIndex);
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

        public void PreemptProcess(PCB PCB, int cpuIndex)
        {
            if (PCB == PCB.Null)
                return;
            SaveRegisters(cpuIndex);
            loadedPCB[cpuIndex] = PCB.Null;
        }
    }
}