namespace VM
{
    public class Interpreter
    {
        public Interpreter(CPU cpu, MainMemory memory)
        {
            this.memory = memory;
            this.cpu = cpu;
        }

        private readonly MainMemory memory;
        private readonly CPU cpu;

        private bool verbose;

        static string[] INSTR_NAME = {
            "ADR", "MOV", "STR", "STRB", "LDR", "LDRB", "BX", "B",
            "BNE", "BGT", "BLT", "BEQ", "CMP", "AND", "ORR", "EOR",
            "ADD", "SUB", "MUL", "DIV", "SWI", "BL", "MVI"
        };

        public void Step(int PID)
        {
            var pcb = memory.GetPCB(PID);
            if (pcb is null)
            {
                memory.SetError("Program " + PID + " not found in program directory to execute.");
                return;
            }

            verbose = pcb.verbose;
            if (!ValidProgramStatus(pcb))
                return;

            VerboseLog("Interpreter beginning execution...");
            memory.SetProgramStatus(PID, ProgramStatus.Running);
            cpu.LoadRegistersFromPCB(pcb);
            var PC = cpu.GetRegister(Reg.PC);
            var Byte = (INSTR)memory.GetMemory(PC);
            VerboseLog("PC: " + PC + " | Instruction: " + INSTR_NAME[(int)Byte]);
            bool halt = Interpret(Byte, PC);
            cpu.IncrementPC(6);
            cpu.SaveRegistersToPCB(pcb); //perhaps this should be done only on context switch? ie when cpu loadedPID changes
            if (halt || cpu.GetRegister(Reg.PC) > pcb.upperMemoryLimit)
            {
                memory.SetProgramStatus(PID, ProgramStatus.Terminated);
                VerboseLog("Program " + PID + " has terminated.");
            }
        }

        private bool Interpret(INSTR Byte, int PC)
        {
            switch (Byte)
            {
                case INSTR.ADR:
                    var register = memory.GetMemory(cpu.GetRegister(Reg.PC) + 1);
                    var value = BitConverter.ToInt32([
                        memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4),
                            memory.GetMemory(PC + 5)
                    ], 0);
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.MOV:
                    register = memory.GetMemory(PC + 1);
                    value = cpu.GetRegister(memory.GetMemory(PC + 2));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.STR:
                    var location = cpu.GetRegister(memory.GetMemory(PC + 2));
                    value = cpu.GetRegister(memory.GetMemory(PC + 1));
                    memory.SetMemory(location, (byte)value);
                    break;
                case INSTR.STRB:
                    location = cpu.GetRegister(memory.GetMemory(PC + 2));
                    value = (byte)cpu.GetRegister(memory.GetMemory(PC + 1)) & 0xFF;
                    memory.SetMemory(location, (byte)value);
                    break;
                case INSTR.LDR:
                    register = memory.GetMemory(PC + 1);
                    value = memory.GetMemory(cpu.GetRegister(memory.GetMemory(PC + 2)));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.LDRB:
                    register = memory.GetMemory(PC + 1);
                    value = (byte)memory.GetMemory(cpu.GetRegister(memory.GetMemory(PC + 2)));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.BX:
                    cpu.SetRegister(Reg.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                    break;
                case INSTR.B:
                    cpu.SetRegister(Reg.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                    break;
                case INSTR.BNE:
                    if (cpu.GetRegister(Reg.Z) != 0)
                    {
                        cpu.SetRegister(Reg.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                    }
                    break;
                case INSTR.BGT:
                    if (cpu.GetRegister(Reg.Z) > 0)
                    {
                        value = BitConverter.ToInt32([
                            memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                        ], 0);
                        cpu.SetRegister(Reg.PC, value - 6);
                    }
                    break;
                case INSTR.BLT:
                    if (cpu.GetRegister(Reg.Z) < 0)
                    {
                        cpu.SetRegister(Reg.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                    }
                    break;
                case INSTR.BEQ:
                    if (cpu.GetRegister(Reg.Z) == 0)
                    {
                        cpu.SetRegister(Reg.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                    }
                    break;
                case INSTR.CMP:
                    value = cpu.GetRegister(memory.GetMemory(PC + 1)) - cpu.GetRegister(memory.GetMemory(PC + 2));
                    cpu.SetRegister(Reg.Z, value);
                    break;
                case INSTR.AND:
                    value = cpu.GetRegister(memory.GetMemory(PC + 1)) & cpu.GetRegister(memory.GetMemory(PC + 2));
                    cpu.SetRegister(Reg.Z, value);
                    break;
                case INSTR.ORR:
                    value = cpu.GetRegister(memory.GetMemory(PC + 1)) | cpu.GetRegister(memory.GetMemory(PC + 2));
                    cpu.SetRegister(Reg.Z, value);
                    break;
                case INSTR.EOR:
                    value = cpu.GetRegister(memory.GetMemory(PC + 1)) ^ cpu.GetRegister(memory.GetMemory(PC + 2));
                    cpu.SetRegister(Reg.Z, value);
                    break;
                case INSTR.ADD:
                    register = memory.GetMemory(PC + 1);
                    value = cpu.GetRegister(memory.GetMemory(PC + 2)) + cpu.GetRegister(memory.GetMemory(PC + 3));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.SUB:
                    register = memory.GetMemory(PC + 1);
                    value = cpu.GetRegister(memory.GetMemory(PC + 2)) - cpu.GetRegister(memory.GetMemory(PC + 3));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.MUL:
                    register = memory.GetMemory(PC + 1);
                    value = cpu.GetRegister(memory.GetMemory(PC + 2)) * cpu.GetRegister(memory.GetMemory(PC + 3));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.DIV:
                    register = memory.GetMemory(PC + 1);
                    value = cpu.GetRegister(memory.GetMemory(PC + 2)) / cpu.GetRegister(memory.GetMemory(PC + 3));
                    cpu.SetRegister(register, value);
                    break;
                case INSTR.SWI:
                    INTRPT Interrupt = (INTRPT)memory.GetMemory(PC + 1);
                    cpu.ModeBit = 0; //switch to kernel mode
                    VerboseLog("Switched mode bit to kernel mode (" + cpu.ModeBit + ")");
                    switch (Interrupt)
                    {
                        case INTRPT.INT0:
                            Console.ReadLine();
                            break;
                        case INTRPT.INT1:
                            Console.WriteLine("The result of register 1 is {0}", cpu.GetRegister(Reg.R1));
                            break;
                        case INTRPT.INT10:
                            return false; //terminate program
                        default:
                            Console.WriteLine("Loading unknown interrupt: {0}", Interrupt);
                            break;
                    }
                    cpu.ModeBit = 1; //switch back to user mode
                    VerboseLog("Switched mode bit to user mode (" + cpu.ModeBit + ")");
                    break;

                case INSTR.BL:
                    cpu.SetRegister(Reg.R5, PC + 6); //store return address in R11
                    cpu.SetRegister(Reg.PC, memory.GetMemory(PC + 1) - 6);
                    break;
                case INSTR.MVI:
                    register = memory.GetMemory(cpu.GetRegister(Reg.PC) + 1);
                    value = BitConverter.ToInt32([
                        memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4),
                            memory.GetMemory(PC + 5)
                    ], 0);
                    cpu.SetRegister(register, value);
                    break;
                default:
                    VerboseLog("Loading unknown instruction: {0}" + Byte);
                    break;
            }
            return true;
        }

        public bool ValidProgramStatus(PCB pcb)
        {
            var PID = pcb.PID;
            switch (pcb.status)
            {
                case ProgramStatus.New:
                    VerboseLog("Program " + PID + " is in NEW state.");
                    memory.SetError("Program " + PID + " is not in a valid state to execute.");
                    return false;
                case ProgramStatus.Ready:
                    VerboseLog("Program " + PID + " is in READY state.");
                    return true;
                case ProgramStatus.Running:
                    memory.SetError("Program " + PID + " is not in a valid state to execute.");
                    VerboseLog("Program " + PID + " is in RUNNING state.");
                    return false;
                case ProgramStatus.Waiting:
                    memory.SetError("Program " + PID + " is not in a valid state to execute.");
                    VerboseLog("Program " + PID + " is in WAITING state.");
                    return false;
                case ProgramStatus.Terminated:
                    memory.SetError("Program " + PID + " is not in a valid state to execute.");
                    VerboseLog("Program " + PID + " is in TERMINATED state.");
                    return false;
                default:
                    return false;
            }
        }

        private void VerboseLog(string message)
        {
            if (verbose)
                Console.WriteLine(message);
        }
    }
}