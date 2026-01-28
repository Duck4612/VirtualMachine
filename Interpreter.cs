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

        public enum INSTR
        {
            ADR = 0,
            MOV = 1,
            STR = 2,
            STRB = 3,
            LDR = 4,
            LDRB = 5,
            BX = 6,
            B = 7,
            BNE = 8,
            BGT = 9,
            BLT = 10,
            BEQ = 11,
            CMP = 12,
            AND = 13,
            ORR = 14,
            EOR = 15,
            ADD = 16,
            SUB = 17,
            MUL = 18,
            DIV = 19,
            SWI = 20,
            BL = 21,
            MVI = 22
        }

        static string[] INSTR_NAME = {
            "ADR", "MOV", "STR", "STRB", "LDR", "LDRB", "BX", "B",
            "BNE", "BGT", "BLT", "BEQ", "CMP", "AND", "ORR", "EOR",
            "ADD", "SUB", "MUL", "DIV", "SWI", "BL", "MVI"
        };

        public enum INTRPT
        {
            INT0 = 0,
            INT1 = 1,
            INT2 = 2,
            INT10 = 10
        }

        public void Execute(string programName) => Execute(programName, false);
        public void Execute(string programName, bool verbose)
        {
            var pInfo = memory.GetProgram(programName);
            this.verbose = verbose;
            switch (pInfo.status)
            {
                case MainMemory.ProgramStatus.New:
                    VerboseLog("Program " + pInfo.programName + " is in NEW state.");
                    break;
                case MainMemory.ProgramStatus.Ready:
                    VerboseLog("Program " + pInfo.programName + " is in READY state.");
                    break;
                case MainMemory.ProgramStatus.Running:
                    memory.SetError("Program " + pInfo.programName + " is not in a valid state to execute.");
                    VerboseLog("Program " + pInfo.programName + " is in RUNNING state.");
                    return;
                case MainMemory.ProgramStatus.Waiting:
                    memory.SetError("Program " + pInfo.programName + " is not in a valid state to execute.");
                    VerboseLog("Program " + pInfo.programName + " is in WAITING state.");
                    return;
                case MainMemory.ProgramStatus.Terminated:
                    memory.SetError("Program " + pInfo.programName + " is not in a valid state to execute.");
                    VerboseLog("Program " + pInfo.programName + " is in TERMINATED state.");
                    return;
                case MainMemory.ProgramStatus.None:
                    memory.SetError("Program " + pInfo.programName + " not loaded in memory.");
                    VerboseLog("Program " + pInfo.programName + " is in NONE state.");
                    return;
            }

            VerboseLog("Interpreter beginning execution...");
            VerboseLog(pInfo.infoMessage);

            pInfo.status = MainMemory.ProgramStatus.Running;

            for (cpu.SetRegister(CPU.REG_ID.PC, pInfo.PC + pInfo.loaderAddress); cpu.GetRegister(CPU.REG_ID.PC) < pInfo.bSize + pInfo.loaderAddress; cpu.SetRegister(CPU.REG_ID.PC, cpu.GetRegister(CPU.REG_ID.PC) + 6))
            {
                var PC = cpu.GetRegister(CPU.REG_ID.PC);
                var Byte = (INSTR)memory.GetMemory(cpu.GetRegister(CPU.REG_ID.PC));
                VerboseLog("PC: " + PC + " | Instruction: " + INSTR_NAME[(int)Byte]);
                switch (Byte)
                {
                    case INSTR.ADR:
                        var register = memory.GetMemory(cpu.GetRegister(CPU.REG_ID.PC) + 1);
                        var value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4),
                            memory.GetMemory(PC + 5)
                        ], 0);
                        cpu.SetRegister(register, value); //value must be + loaderAddress
                        break;
                    case INSTR.MOV:
                        register = memory.GetMemory(PC + 1);
                        value = cpu.GetRegister(memory.GetMemory(PC + 2));
                        cpu.SetRegister(register, value);
                        break;
                    case INSTR.STR:
                        var location = cpu.GetRegister(memory.GetMemory(PC + 2));
                        byte[] values = BitConverter.GetBytes(cpu.GetRegister(memory.GetMemory(PC + 1)));
                        memory.SetMemory(location, values[0]);
                        memory.SetMemory(location + 1, values[1]);
                        memory.SetMemory(location + 2, values[2]);
                        memory.SetMemory(location + 3, values[3]);
                        break;
                    case INSTR.STRB:
                        location = cpu.GetRegister(memory.GetMemory(PC + 2));
                        values = BitConverter.GetBytes(cpu.GetRegister(memory.GetMemory(PC + 1)));
                        memory.SetMemory(location, values[0]);
                        break;
                    case INSTR.LDR:
                        register = memory.GetMemory(PC + 1);
                        var register2 = cpu.GetRegister(memory.GetMemory(PC + 2));
                        value = BitConverter.ToInt32([
                                memory.GetMemory(register2),
                            memory.GetMemory(register2+ 1),
                            memory.GetMemory(register2+ 2),
                            memory.GetMemory(register2+ 3)
                        ], 0);
                        cpu.SetRegister(register, value);
                        break;
                    case INSTR.LDRB:
                        register = memory.GetMemory(PC + 1);
                        register2 = cpu.GetRegister(memory.GetMemory(PC + 2));
                        value = memory.GetMemory(register2);
                        cpu.SetRegister(register, value);
                        break;
                    case INSTR.BX:
                        cpu.SetRegister(CPU.REG_ID.PC, cpu.GetRegister(memory.GetMemory(PC + 1)) - 6);
                        break;
                    case INSTR.B:
                        value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                        cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress 
                        break;
                    case INSTR.BNE:
                        if (cpu.GetRegister(CPU.REG_ID.Z) != 0)
                        {
                            value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                            cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress 
                        }
                        break;
                    case INSTR.BGT:
                        if (cpu.GetRegister(CPU.REG_ID.Z) > 0)
                        {
                            value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                            cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress
                        }
                        break;
                    case INSTR.BLT:
                        if (cpu.GetRegister(CPU.REG_ID.Z) < 0)
                        {
                            value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                            cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress
                        }
                        break;
                    case INSTR.BEQ:
                        if (cpu.GetRegister(CPU.REG_ID.Z) == 0)
                        {
                            value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                            cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress
                        }
                        break;
                    case INSTR.CMP:
                        value = cpu.GetRegister(memory.GetMemory(PC + 1)) - cpu.GetRegister(memory.GetMemory(PC + 2));
                        cpu.SetRegister(CPU.REG_ID.Z, value);
                        break;
                    case INSTR.AND:
                        value = cpu.GetRegister(memory.GetMemory(PC + 1)) & cpu.GetRegister(memory.GetMemory(PC + 2));
                        cpu.SetRegister(CPU.REG_ID.Z, value);
                        break;
                    case INSTR.ORR:
                        value = cpu.GetRegister(memory.GetMemory(PC + 1)) | cpu.GetRegister(memory.GetMemory(PC + 2));
                        cpu.SetRegister(CPU.REG_ID.Z, value);
                        break;
                    case INSTR.EOR:
                        value = cpu.GetRegister(memory.GetMemory(PC + 1)) ^ cpu.GetRegister(memory.GetMemory(PC + 2));
                        cpu.SetRegister(CPU.REG_ID.Z, value);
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
                                Console.WriteLine("The result of register 1 is {0}", cpu.GetRegister(CPU.REG_ID.R1));
                                break;
                            case INTRPT.INT10:
                                return; //terminate program
                            default:
                                Console.WriteLine("Loading unknown interrupt: {0}", Interrupt);
                                break;
                        }
                        cpu.ModeBit = 1; //switch back to user mode
                        VerboseLog("Switched mode bit to user mode (" + cpu.ModeBit + ")");
                        break;

                    case INSTR.BL:
                        cpu.SetRegister(CPU.REG_ID.R5, PC + 6); //store return address in R11
                        value = BitConverter.ToInt32([
                                memory.GetMemory(PC + 1),
                            memory.GetMemory(PC + 2),
                            memory.GetMemory(PC + 3),
                            memory.GetMemory(PC + 4)
                            ], 0);
                        cpu.SetRegister(CPU.REG_ID.PC, value - 6); //value must be + loaderAddress 
                        break;
                    case INSTR.MVI:
                        register = memory.GetMemory(cpu.GetRegister(CPU.REG_ID.PC) + 1);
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
                Console.WriteLine("Executed");
            }
        }

        private void VerboseLog(string message)
        {
            if (verbose)
                Console.WriteLine(message);
        }
    }
}