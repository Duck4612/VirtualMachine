using System;

namespace VM
{
    public class MYVM(MainMemory memory, Loader loader, Interpreter interpreter) : IShell
    {
        private readonly MainMemory memory = memory;
        private readonly Loader loader = loader;
        private readonly Interpreter interpreter = interpreter;

        public string shellPrompt => "MYVM> ";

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
                        loader.Load(command[2], true);
                    }
                    else
                    {
                        loader.Load(command[1]);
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
                        interpreter.Execute(command[2], true);
                    }
                    else
                    {
                        interpreter.Execute(command[1]);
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
                                memory.CoreDump(true);
                            }
                            else
                            {
                                memory.CoreDump(command[1], false);
                            }
                            break;
                        case 3:
                            if (command[1].ToLower() == "-v")
                            {
                                memory.CoreDump(command[2], true);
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
                                memory.ErrorDump(true);
                            }
                            else
                            {
                                memory.ErrorDump(command[1], false);
                            }
                            break;
                        case 3:
                            if (command[1].ToLower() == "-v")
                            {
                                verbose = true;
                                memory.ErrorDump(command[2], false);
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
                    Console.WriteLine("Unknown MYVM command: {0}", command[0]);
                    Console.WriteLine("For a help or a list of commands use 'help'");
                    break;
            }
        }

        private void Help()
        {
            Console.WriteLine("MYVM Shell Help:");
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
