public static class Exec
{
    public static readonly ExecutionResult Continue = new ExecutionResult.Continue();
    public static readonly ExecutionResult Halt = new ExecutionResult.Halt();
    public static readonly ExecutionResult Block = new ExecutionResult.Block();

    public static ExecutionResult Trap(INTRPT swi) => new ExecutionResult.Trap(swi);
    public static ExecutionResult Fault(ErrorCode error) => new ExecutionResult.Fault(error);
}