namespace VM
{
    public class ConsoleDiagnosticsOutput : IDiagnosticsOutput
    {
        public void Write(string message) => Console.WriteLine(message);
    }
}