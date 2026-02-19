
using System.Diagnostics;

public class VM(Kernel kernel) : IShell
{
    private readonly Kernel kernel = kernel;

	public string shellPrompt => "VM> ";
    private const string osxUsage = "OSX Usage: osx <program1.asm> [loaderAddress 1] ... <programN.asm> [loaderAddress N]\nDefault loaderAddress is 0.";
    private const string loadUsage = "Load Usage: load [-vb] <program.osx>\nUse -vb for verbose program output.";
    private const string executeUsage = "Execute Usage: execute [-vb] <program1.osx> <arrival time 1> ... <programN.osx> <arrival time N>\nUse -vb for verbose program output.";
    private const string errordumpUsage = "Errordump Usage: errordump";
    private const string verboseUsage = "Use -v in any command to enable kernel verbose mode.";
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
        if (command.Contains("-v"))
        {
            kernel.EnableVerboseMode();
            CommandInterpreter([.. command.Where(c => c != "-v")]);
            return;
        }

        if (command.Length == 0)
            return;

        switch (command[0].ToLower())
        {
            case "vm":
                var vm = new VM(kernel);
                vm.Run();
                return;
            case "myvm":
                var myvm = new MYVM(kernel);
                myvm.Run();
                return;
            case "osx":
                Assemble(command);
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
            case "ls":
                kernel.LS();
                break;
            case "quit":
                Environment.Exit(0);
                break;
            case "time":
                kernel.PrintTime();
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

    private void Load(string[] command, bool verbose = false)
    {
        if (command.Contains("-vb"))
        {
            Load([.. command.Where(c => c != "-vb")], verbose: true);
            return;
        }

        if (command.Length != 2)
        {
            Console.WriteLine(loadUsage);
            return;
        }
        
        string path = command[1];
        var program = new List<(string path, int arrival, bool verbose)>
        {
            (path, -1, verbose)
        };
        Console.WriteLine("load request with verbose: " + verbose);
        kernel.SubmitPrograms(program);
    }

    private void Execute(string[] command, bool verbose = false)
    {
        if (command.Contains("-vb"))
        {
            Execute([.. command.Where(c => c != "-vb")], verbose: true);
            return;
        }

        if (command.Length < 3 || command.Length % 2 == 0)
        {
            Console.WriteLine(executeUsage);
            return;
        }

        var programs = new List<(string path, int arrival, bool verbose)>();

        for (int i = 1; i < command.Length; i += 2)
        {
            if (!int.TryParse(command[i + 1], out int arrival))
            {
                Console.WriteLine("Invalid arrival time: " + command[i + 1]);
                return;
            }

            programs.Add((command[i], arrival, verbose));
        }
        Console.WriteLine("execute request with verbose: " + verbose);
        kernel.SubmitPrograms(programs);
    }

    private void Assemble(string[] command)
    {
        if (command.Length == 1)
        {
            Console.WriteLine(osxUsage);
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

