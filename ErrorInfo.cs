namespace VM
{
    public record ErrorInfo(ErrorCode ErrorCode, int Timestamp, string? Message);
}