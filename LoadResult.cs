public class LoadResult
{
    public bool Success { get; }
    public LoadInfo? Info { get; }
    public ErrorCode? Error { get; }

    private LoadResult(bool success, LoadInfo? info, ErrorCode? error)
    {
        Success = success;
        Info = info;
        Error = error;
    }

    public static LoadResult Ok(LoadInfo info)
        => new(true, info, null);

    public static LoadResult Fail(ErrorCode error)
        => new(false, null, error);
}
