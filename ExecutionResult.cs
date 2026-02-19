public abstract record ExecutionResult
{
    public record Continue(string VerboseMsg) : ExecutionResult;
    public record Halt(string VerboseMsg) : ExecutionResult;
    public record Block(string VerboseMsg) : ExecutionResult;
    public record Trap(INTRPT Interrupt, string VerboseMsg) : ExecutionResult;
    public record Fault(ErrorCode Error, string VerboseMsg) : ExecutionResult;
}

