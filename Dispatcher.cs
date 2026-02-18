public class Dispatcher()
{
    public void ContextSwitch(CPU cpu, PCB newPCB, PCB currentPCB)
    {
        if (currentPCB != PCB.Null)
        {
            currentPCB.registers = cpu.SaveContex();
        }
        cpu.LoadContex(newPCB.registers);
    }
}
