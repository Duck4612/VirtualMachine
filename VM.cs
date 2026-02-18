
using System.Diagnostics;

public class VM(Kernel kernel) : IShell
{
    private readonly Kernel kernel = kernel;

	public string shellPrompt => "VM> ";
    private const string osxUsage = "OSX Usage: osx <program.asm> <loaderAddress>";
    private const string loadUsage = "Load Usage: load [-v] <program.osx>\nUse -v for verbose output.";
    private const string executeUsage = "Execute Usage: execute [-v] <program.osx>\nUse -v for verbose output.";
    private const string coredumpUsage = "Coredump Usage: coredump [-v] <program.osx>\nUse -v for verbose output.";
    private const string errordumpUsage = "Errordump Usage: errordump [-v] [<program.osx>]\nUse -v for verbose output. Dumps the entire error log if no program is specified.";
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
            case "coredump":
                Coredump(command);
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
            case "debug":
                kernel.DebugLog();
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
        Console.WriteLine(coredumpUsage);
        Console.WriteLine(errordumpUsage);
        Console.WriteLine(quitUsage);
        Console.WriteLine(helpUsage);
    }

    private void Load(string[] command)
    {
        if (command.Length != 2)
        {
            Console.WriteLine(loadUsage);
            return;
        }

        string path = command[1];

        kernel.LoadProgram(path);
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
        if (command.Length != 3)
        {
            Console.WriteLine(osxUsage);
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName = "osx.exe", // or full path
            Arguments = $"{command[1]} {command[2]}",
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

    private void Coredump(string[] command)
    {
        string? program = command.FirstOrDefault(c => c.EndsWith(".osx"));
        if (program is null && command.Length > 1)
        {
            Console.WriteLine(coredumpUsage);
            return;
        }
        kernel.CoreDump(program);
    }

    private void Errordump(string[] command)
    {
        string? program = command.FirstOrDefault(c => c.EndsWith(".osx"));
        if (program is null && command.Length > 1)
        {
            Console.WriteLine(errordumpUsage);
            return;
        }
        kernel.ErrorDump(program);
    }

}

