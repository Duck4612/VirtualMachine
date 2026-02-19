using System;

public class LoaderManager
{
    private readonly Kernel kernel;
    private readonly Loader loader;
    private readonly List<ProgramArrival> arrivalQueue;
    public LoaderManager(Kernel kernel, Loader loader)
	{
        this.kernel = kernel;
        this.loader = loader;
        arrivalQueue = new();
    }

    private void LogError(ErrorCode errorCode, int PID = 0) => kernel.LogError(errorCode, PID);
    public void SubmitPrograms(List<(string path, int arrival, bool verbose)> programs) 
    {
        foreach (var (path, arrival, verbose) in programs)
        {
            arrivalQueue.Add(new ProgramArrival(path, arrival, verbose));
        }
    }

    public void AdmitArrivals(int tickCount)
    {
        for (int i = arrivalQueue.Count - 1; i >= 0; i--)
        {
            if (arrivalQueue[i].ArrivalTime <= tickCount)
            {
                AdmitProgramToJobQueue(arrivalQueue[i].Path, arrivalQueue[i].Verbose);
                arrivalQueue.RemoveAt(i);
            }
        }
    }

    private void AdmitProgramToJobQueue(string path, bool verbose)
    {
        var loadResult = loader.ExtractHeader(path, verbose);
        if (ValidLoad(loadResult))
        {
            kernel.VerboseLog("Admitting " + path + " to job queue");
            kernel.RegisterPCB(loadResult.Info!);
        }
    }

    private bool ValidLoad(LoadResult loadResult)
    {
        if (!loadResult.Success)
        {
            LogError(ErrorCode.InvalidLoadInfo);
            return false;
        }
        if (loadResult.Error != null)
        {
            LogError(loadResult.Error!.Value);
            return false;
        }

        if (loadResult.Info == null)
        {
            LogError(ErrorCode.InvalidLoadInfo);
            return false;
        }

        var addressLowerBound = loadResult.Info.LoaderAddress;
        var addressUpperBound = loadResult.Info.LoaderAddress + loadResult.Info.BSize - 1;

        if (!kernel.AllocateMemory(addressLowerBound, addressUpperBound))
        {
            // The specific error is logged in AllocateMemory, so we don't need to log it again here.
            return false;
        }

        return true;
    }

    public void LoadJobQueue()
    {
        var nextPCB = kernel.GetNextJob();
        if (nextPCB != PCB.Null)
        {
            kernel.VerboseLog("Loading " + nextPCB.path + " with PID " + nextPCB.PID);
            loader.LoadProgram(nextPCB, kernel.WriteToMemory);
            kernel.SetStatus(nextPCB, ProgramStatus.Ready);
            LoadJobQueue();
            return;
        }
    }

    public void LS()
    {
        foreach (var file in Directory.GetFiles(".", "*.osx"))
        {
            Console.WriteLine(Path.GetFileName(file));
        }
    }
}
