public abstract record ExecutionResult
{
    public record Continue : ExecutionResult;
    public record Halt : ExecutionResult;
    public record Block : ExecutionResult;
    public record Trap(INTRPT Interrupt) : ExecutionResult;
    public record Fault(ErrorCode Error) : ExecutionResult;
}

