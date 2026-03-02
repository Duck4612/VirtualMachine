namespace VM
{
    public static class Exec
    {
        public static ExecutionResult Continue(string VerboseMsg = "") => new ExecutionResult.Continue(VerboseMsg);
        public static ExecutionResult Halt(string VerboseMsg = "") => new ExecutionResult.Halt(VerboseMsg);
        public static ExecutionResult Block(string VerboseMsg = "") => new ExecutionResult.Block(VerboseMsg);

        public static ExecutionResult Trap(INTRPT swi, string VerboseMsg = "") => new ExecutionResult.Trap(swi, VerboseMsg);
        public static ExecutionResult Fault(ErrorCode error, string VerboseMsg = "") => new ExecutionResult.Fault(error, VerboseMsg);
    }
}