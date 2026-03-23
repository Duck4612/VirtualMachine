namespace VM
{
    public abstract record ExecutionResult
    {
        public record Continue(string? Message = null) : ExecutionResult;
        public record Halt(string? Message = null) : ExecutionResult;
        public record Block(string? Message = null) : ExecutionResult;
        public record Trap(INTRPT Interrupt, string? Message = null) : ExecutionResult;
        public record Fault(ErrorCode Error, string Message) : ExecutionResult;
    }
}
