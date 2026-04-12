namespace VM
{
    public class Dispatcher(Kernel kernel, CPU[] CPU)
    {
        private readonly PCB[] loadedPCB = PCB.Array(CPU.Length);
        private readonly CPU[] cpu = CPU;
        private readonly Kernel kernel = kernel;

        public void EnterKernelMode(PCB PCB, int i)
        {
            cpu[i].EnterKernelMode();
            if (PCB != PCB.Null)
            {
                cpu[i].SaveContext(PCB.registers);
                loadedPCB[i] = PCB.Null;
            }
        }

        public void SetRegister(int cpuIndex, int reg, int value)
        {
            cpu[cpuIndex].SetRegister((Reg)reg, value);
        }

        public void EnterUserMode(PCB PCB, int i)
        {
            if (PCB != PCB.Null)
            {
                cpu[i].SetCurrentProcess(PCB.PID);
                cpu[i].LoadContext(PCB.registers);
            }
            cpu[i].EnterUserMode();
        }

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
                if (nextPCB.Status != ProgramStatus.Running)
                    kernel.Request(new ProcessRequest.SetStatus(PID: nextPCB.PID, Status: ProgramStatus.Running));
                cpu[cpuIndex].SetCurrentProcess(nextPCB.PID);
                cpu[cpuIndex].LoadContext(nextPCB.registers);
            }

            loadedPCB[cpuIndex] = nextPCB;
        }

        private void SaveRegisters(int cpuIndex)
        {
            cpu[cpuIndex].SaveContext(loadedPCB[cpuIndex].registers);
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