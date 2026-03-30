namespace VM
{
    public static class VMPaths
    {
        public static readonly string ProgramDirectory =
            Path.Combine(Directory.GetCurrentDirectory(), "Programs");

        public static string ResolveProgramPath(string fileName)
        {
            // If already a full/relative path that exists, use it
            if (File.Exists(fileName))
                return fileName;

            // Otherwise, resolve to Programs folder
            return Path.Combine(ProgramDirectory, fileName);
        }
    }
}