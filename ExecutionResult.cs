namespace VM
{
    public abstract record ExecutionResult
    {
        public record Continue(string Message) : ExecutionResult;
        public record Halt(string Message) : ExecutionResult;
        public record Block(string Message) : ExecutionResult;
        public record Trap(INTRPT Interrupt, string Message) : ExecutionResult;
        public record Fault(ErrorCode Error, string Message) : ExecutionResult;
    }
}
