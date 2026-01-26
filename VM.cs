using System;

namespace VM
{
	public class VM(MainMemory memory, Loader loader, Interpreter interpreter) : IShell
	{
        private readonly MainMemory memory = memory;
        private readonly Loader loader = loader;
        private readonly Interpreter interpreter = interpreter;
        private bool verbose;

		public string shellPrompt => "VM> ";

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
            switch (command[0].ToLower())
            {
                case "vm":
                    var vm = new VM(memory, loader, interpreter);
                    vm.Run();
                    return;
                case "myvm":
                    var myvm = new MYVM(memory, loader, interpreter);
                    myvm.Run();
                    return;

                case "load":
                    if (command.Length < 2 || command.Length > 3)
                    {
                        Console.WriteLine("Usage: load [-v] <program.osx>");
                        return;
                    }
                    if (command[1].ToLower() == "-v")
                    {
                        if (command.Length < 3)
                        {
                            Console.WriteLine("Usage: load [-v] <program.osx>");
                            return;
                        }
                        verbose = true;
                        loader.AddFileToLoad(command[2], verbose);
                    }
                    else
                    {
                        verbose = false;
                        loader.AddFileToLoad(command[1], verbose);
                    }
                    break;
                case "run":
                    if (command.Length < 2 || command.Length > 3)
                    {
                        Console.WriteLine("Usage: run [-v] <program.osx>");
                        return;
                    }
                    if (command[1].ToLower() == "-v")
                    {
                        if (command.Length < 3)
                        {
                            Console.WriteLine("Usage: run [-v] <program.osx>");
                            return;
                        }
                        verbose = true;
                        interpreter.Execute(memory.PIDFromName(command[2]), verbose);
                    }
                    else
                    {
                        verbose = false;
                        interpreter.Execute(memory.PIDFromName(command[1]), verbose);
                    }
                    break;
                case "coredump":
                    switch (command.Length)
                    {
                        case 1:
                            memory.CoreDump(false);
                            return;
                        case 2:
                            if (command[1].ToLower() == "-v")
                            {
                                verbose = true;
                                memory.CoreDump(verbose);
                            }
                            else
                            {
                                verbose = false;
                                memory.CoreDump(memory.PIDFromName(command[1]), verbose);
                            }
                            break;
                        case 3:
                            if (command[1].ToLower() == "-v")
                            {
                                verbose = true;
                                memory.CoreDump(memory.PIDFromName(command[2]), verbose);
                            }
                            else
                            {
                                Console.WriteLine("Usage: coredump [-v] [<program.osx>]");
                                return;
                            }
                            break;
                        default:
                            Console.WriteLine("Usage: coredump [-v] [<program.osx>]");
                            return;
                    }
                    break;
                case "errordump":
                    switch (command.Length)
                    {
                        case 1:
                            memory.ErrorDump(false);
                            return;
                        case 2:
                            if (command[1].ToLower() == "-v")
                            {
                                verbose = true;
                                memory.ErrorDump(verbose);
                            }
                            else
                            {
                                verbose = false;
                                memory.ErrorDump(command[1], verbose);
                            }
                            break;
                        case 3:
                            if (command[1].ToLower() == "-v")
                            {
                                verbose = true;
                                memory.ErrorDump(command[2], verbose);
                            }
                            else
                            {
                                Console.WriteLine("Usage: errordump [-v] [<program.osx>]");
                                return;
                            }
                            break;
                        default:
                            Console.WriteLine("Usage: errordump [-v] [<program.osx>]");
                            return;
                    }
                    break;
                case "quit":
                    Environment.Exit(0);
                    break;
                case "help":
                    Help();
                    break;
                default:
                    Console.WriteLine("Unknown VM command: {0}", command[0]);
                    Console.WriteLine("For a help or a list of commands use 'help'");
                    break;
            }
        }

        private void Help()
        {
            Console.WriteLine("VM Shell Help:");
            Console.WriteLine("load [-v] <program.osx>  : Load an osx file into memory. Use -v for verbose output.");
            Console.WriteLine("run [-v] <program.osx> : Run a program from memory. Use -v for verbose output.");
            Console.WriteLine("coredump [-v] [<program.osx>] : Dump the contents of memory to a file. Use -v for verbose output.");
            Console.WriteLine("errordump [-v] [<program.osx>]    : Dump the error log related to a program. Use -v for verbose output. Dumps the entire error log if no program is specified.");
            Console.WriteLine("exit                : Exit the current shell (return to VM shell).");
            Console.WriteLine("quit               : Quit the virtual machine.");
            Console.WriteLine("help                : Display this help message.");
        }
	}
}
