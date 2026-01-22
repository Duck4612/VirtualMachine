using System;

namespace VM
{
    public interface IShell
    {
        string shellPrompt { get; }

        void Run();
        void CommandInterpreter(string[] command);
    }
}
