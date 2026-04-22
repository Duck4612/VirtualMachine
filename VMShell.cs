
using System.Diagnostics;

namespace VM
{
    public class VMShell(KernelFacade kernel) : IShell
    {
        private readonly KernelFacade kernel = kernel;

        public string shellPrompt => "VM> ";
        private const string osxUsage = "OSX Usage: osx <program1.asm> [loaderAddress 1] ... <programN.asm> [loaderAddress N]\nDefault loaderAddress is 0.\n Alternate Usage: osx update";
        private const string loadUsage = "Load Usage: load <program.osx>";
        private const string executeUsage = "Execute Usage: execute <program1.osx> <arrival time 1> ... <programN.osx> <arrival time N>";
        private const string errordumpUsage = "Errordump Usage: errordump";
        private const string verboseUsage = "Usage: verbose [level|flag|show] ...";
        private const string verboseFlagUsage = "Usage: verbose flag [+flag|-flag]";
        private const string verboseFlags = "[none|scheduler|process|memory|traps|cpu|queues|error|all]";
        private const string verboseLevelUsage = "Usage: verbose level [none|info|detailed|debug|trace]";
        private const string schedUsage = "Usage: sched <algorithm> [time quantum]";
        private const string schedAlgorithms = "[fcfs|rr <time quantum>|mlq <base time quantum> <quantum ratio>]";
        private const string helpUsage = "For a help or a list of commands use 'help'";

        private const string quitUsage = "Quit : Quit the virtual machine.";

        public void Run()
        {
            while (true)
            {
                Console.Write(shellPrompt);

                string? input = Console.ReadLine();
                if (input is null)
                    break;

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                string[] command = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                CommandInterpreter(command);
            }
        }

        public void CommandInterpreter(string[] command)
        {
            if (command.Length == 0)
                return;

            switch (command[0].ToLower())
            {
                case "vm":
                    var vm = new VMShell(kernel);
                    vm.Run();
                    return;
                case "myvm":
                    var myvm = new VMShell(kernel);
                    myvm.Run();
                    return;
                case "osx":
                    Assemble(command);
                    break;
                case "asmb":
                    Assembler(command);
                    break;
                case "load":
                    Load(command);
                    break;
                case "execute":
                    Execute(command);
                    break;
                case "errordump":
                    Errordump(command);
                    break;
                case "verbose":
                    HandleVerboseCommand(command);
                    break;
                case "gantt":
                    Gantt(command);
                    break;
                case "stats":
                    ProgramStats(command);
                    break;
                case "sched":
                    Sched(command);
                    break;
                case "ls":
                    kernel.LS();
                    break;
                case "debug":
                    kernel.DebugDump();
                    break;
                case "ipcdump":
                    kernel.IPCDump();
                    break;
                case "reboot":
                    kernel.Reboot();
                    break;
                case "halt":
                    kernel.Halt();
                    break;
                case "kill":
                    if (!(command.Length > 1))
                        break;
                    if (!int.TryParse(command[1], out int value))
                        break;
                    kernel.Kill(value);
                    break;
                case "quit":
                    Environment.Exit(0);
                    break;
                case "help":
                    Help();
                    break;
                default:
                    Console.WriteLine("Unknown VM command: {0}", command[0]);
                    Console.WriteLine();
                    break;
            }
        }

        private void Help()
        {
            Console.WriteLine("VM Shell Help:");
            Console.WriteLine(loadUsage);
            Console.WriteLine(executeUsage);
            Console.WriteLine(osxUsage);
            Console.WriteLine(errordumpUsage);
            Console.WriteLine(verboseUsage);
            Console.WriteLine(quitUsage);
            Console.WriteLine(helpUsage);
        }


        private void Sched(string[] command)
        {
            if (command.Length == 1)
            {
                Console.WriteLine(schedUsage);
                Console.WriteLine(schedAlgorithms);
                return;
            }

            switch (command[1])
            {
                case "fcfs":
                    kernel.SetSchedulingAlgorithm(new FCFS());
                    break;
                case "rr":
                    if (command.Length < 3 || !int.TryParse(command[2], out int timeQuantum) || timeQuantum <= 0)
                    {
                        Console.WriteLine("Invalid or missing time quantum for Round Robin scheduling.");
                        Console.WriteLine(schedUsage);
                        return;
                    }
                    kernel.SetSchedulingAlgorithm(new RoundRobin(timeQuantum));
                    break;
                case "mlq":
                    if (command.Length < 4 || !int.TryParse(command[2], out timeQuantum) || !int.TryParse(command[3], out int quantumRatio) || timeQuantum <= 0)
                    {
                        Console.WriteLine("Invalid or missing time quantum for Round Robin scheduling.");
                        Console.WriteLine(schedUsage);
                        return;
                    }
                    kernel.SetSchedulingAlgorithm(new MultiLevelFeedback(timeQuantum, quantumRatio));
                    break;
                case "show":
                    kernel.ScheduleDetails();
                    break;
                default:
                    Console.WriteLine("Unknown scheduling algorithm: {0}", command[1]);
                    Console.WriteLine(schedUsage);
                    break;
            }
        }
        private void Gantt(string[] command)
        {
            if (command.Length == 1)
            {
                kernel.PrintGanttChart();
            }
            else if (command[1] == "-c")
            {
                kernel.ClearGanttRecords();
            }
        }

        private void ProgramStats(string[] command)
        {
            if (command.Length == 1)
            {
                kernel.PrintSchedulingStats();
            }
            else if (command[1] == "-c")
            {
                kernel.ClearSchedulingRecords();
            }
        }

        private void HandleVerboseCommand(string[] command)
        {
            if (command.Length < 2)
            {
                Console.WriteLine(verboseUsage);
                Console.WriteLine(verboseFlagUsage);
                Console.WriteLine(verboseFlags);
                Console.WriteLine(verboseLevelUsage);
                return;
            }

            switch (command[1].ToLower())
            {
                case "level":
                    SetVerboseLevel(command);
                    break;

                case "flag":
                    ModifyVerboseFlags(command);
                    break;

                case "show":
                    ShowVerboseSettings();
                    break;

                case "clear":
                    kernel.DisableVerboseFlag(VerboseFlags.All);
                    break;

                default:
                    Console.WriteLine(verboseUsage);
                    break;
            }
        }

        private void SetVerboseLevel(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine(verboseLevelUsage);
                return;
            }

            if (Enum.TryParse(args[2], true, out VerboseLevel level))
            {
                kernel.SetVerboseLevel(level);
            }
            else
            {
                Console.WriteLine("Invalid verbose level.");
                Console.WriteLine(verboseLevelUsage);
            }
        }

        private void ModifyVerboseFlags(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine(verboseFlagUsage);
                Console.WriteLine(verboseFlags);
                return;
            }

            for (int i = 2; i < args.Length; i++)
            {
                string input = args[i].ToLower();

                bool add = input.StartsWith("+");
                bool remove = input.StartsWith("-");

                string flagName = input.TrimStart('+', '-');

                if (!Enum.TryParse(flagName, true, out VerboseFlags flag))
                {
                    Console.WriteLine("Invalid verbose flag.");
                    return;
                }

                if (add)
                {
                    kernel.EnableVerboseFlag(flag);
                }

                else if (remove)
                {
                    kernel.DisableVerboseFlag(flag);
                }

                else
                {
                    Console.WriteLine("Usage: verbose flag [+flag|-flag]");
                }
            }
        }

        private void ShowVerboseSettings()
        {
            kernel.DisplayVerboseSettings();
        }


        private void Load(string[] command)
        {
            if (command.Length != 2)
            {
                Console.WriteLine(loadUsage);
                return;
            }

            string path = command[1];
            var program = new List<(string path, int arrival)>
            {
                (path, -1)
            };
            kernel.SubmitPrograms(program);
        }

        private void Execute(string[] command)
        {

            if (command.Length < 3 || command.Length % 2 == 0)
            {
                Console.WriteLine(executeUsage);
                return;
            }

            var programs = new List<(string path, int arrival)>();

            for (int i = 1; i < command.Length; i += 2)
            {
                if (!int.TryParse(command[i + 1], out int arrival))
                {
                    Console.WriteLine("Invalid arrival time: " + command[i + 1]);
                    return;
                }

                programs.Add((command[i], arrival));
            }
            kernel.SubmitPrograms(programs);
        }

        private void Assemble(string[] command)
        {
            if (command.Length == 1)
            {
                Console.WriteLine(osxUsage);
                return;
            }

            if (command[1] == "update")
            {
                Reassemble();
                return;
            }

            var asmFiles = new List<(string file, int loaderAddress)>();

            for (int i = 1; i < command.Length; i++)
            {
                string file = command[i];
                int loaderAddress = 0;
                if (i + 1 < command.Length && int.TryParse(command[i + 1], out loaderAddress))
                {
                    i++; // Skip the loader address argument
                }
                asmFiles.Add((file, loaderAddress));
            }

            Compile(asmFiles);
        }

        private void Reassemble()
        {
            var asmFiles = new List<(string file, int loaderAddress)>();
            string[] files = {
            "adr.asm", "mov.asm", "str.asm", "strb.asm", "ldr.asm",
            "ldrb.asm", "bx.asm", "b.asm", "bne.asm", "bgt.asm",
            "blt.asm", "beq.asm", "cmp.asm", "and.asm", "orr.asm",
            "eor.asm", "add.asm", "sub.asm", "mult.asm", "div.asm", "bl.asm"
        };

            for (int i = 1; i < files.Length; i++)
            {
                int loaderAddress = i * 100;

                asmFiles.Add((files[i], loaderAddress));
            }
            Compile(asmFiles);
        }

        private void Compile(List<(string file, int loaderAddress)> asmFiles)
        {
            foreach (var asm in asmFiles)
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "osx.exe", // or full path
                    Arguments = $"{asm.file} {asm.loaderAddress}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var proc = Process.Start(psi);
                proc!.WaitForExit();
                Console.WriteLine(proc.StandardOutput.ReadToEnd());
                if (proc.ExitCode != 0)
                    Console.WriteLine(proc.StandardError.ReadToEnd());
            }
        }
        private async void Assembler(string[] command)
        {
            var args = "";

            foreach (var arg in command.Where(c => c != "asmb"))
            {
                if (arg.EndsWith(".asm"))
                {
                    var resolved = VMPaths.ResolveProgramPath(arg);
                    args += $"\"{resolved}\" ";
                }
                else
                {
                    args += arg + " ";
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = VMPaths.ResolveProgramPath("Assembler.exe"),
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var proc = Process.Start(psi);
            string output = await proc!.StandardOutput.ReadToEndAsync();
            string error = await proc.StandardError.ReadToEndAsync();

            await proc.WaitForExitAsync();

            Console.WriteLine(output);

            if (proc.ExitCode != 0)
                Console.WriteLine(error);
        }


        private void Errordump(string[] command)
        {
            if (command.Length > 1)
            {
                Console.WriteLine(errordumpUsage);
                return;
            }
            kernel.ErrorDump();
        }
    }
}

