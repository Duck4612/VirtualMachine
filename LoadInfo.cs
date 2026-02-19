public record LoadInfo(
    int BSize, 
    int PC, 
    int LoaderAddress, 
    string FilePath,
    bool Verbose
);