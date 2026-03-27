namespace VM
{
    public record LoaderRequest(
        LoaderOperation Operation,
        List<(string path, int arrival)>? Programs = null,
        int TickCount = 0,
        (string path, int arrival)? Program = null
    ) : KernelRequest;
}