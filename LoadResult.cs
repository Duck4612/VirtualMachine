namespace VM
{
    public class LoadResult
    {
        public bool Success { get; }
        public LoadInfo? Info { get; }
        public ErrorCode? Error { get; }
        public string? ErrorMessage { get; }
        private LoadResult(bool success, LoadInfo? info, ErrorCode? error = null, string? message = null)
        {
            Success = success;
            Info = info;
            Error = error;
            ErrorMessage = message;
        }

        public static LoadResult Ok(LoadInfo info)
            => new(true, info);

        public static LoadResult Fail(ErrorCode error, string? message)
            => new(false, null, error, message);
    }
}