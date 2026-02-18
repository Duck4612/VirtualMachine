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
    public void SubmitProgram(string path, int arrival = -1)
    {
        arrivalQueue.Add(new ProgramArrival(path, arrival));
    }
    public void SubmitPrograms(List<(string path, int arrival)> programs) 
    {
        foreach (var program in programs)
        {
            arrivalQueue.Add(new ProgramArrival(program.path, program.arrival));
        }
    }

    public void LoadJobQueue()
    {
        var nextPCB = kernel.GetNextJob();
        if (nextPCB != PCB.Null)
        {
            kernel.VerboseLog("Loading " + nextPCB.path + " with PID " + nextPCB.PID);
            var loadInfo = new LoadInfo(nextPCB.addressUpperBound - nextPCB.addressLowerBound + 1, nextPCB.registers.reg[(int)Reg.PC], nextPCB.addressLowerBound, kernel.processManager.processTable[nextPCB.PID].path);
            loader.LoadProgram(loadInfo, kernel.WriteToMemory);
            kernel.SetStatus(nextPCB, ProgramStatus.Ready);
            LoadJobQueue();
            return;
        }

        //kernel.VerboseLog("Finished loading jobs queue");
    }

    public void AdmitArrivals(int tickCount)
    {
        for (int i = arrivalQueue.Count - 1; i >= 0; i--)
        {
            if (arrivalQueue[i].ArrivalTime <= tickCount)
            {
                AdmitProgramToJobQueue(arrivalQueue[i].Path);
                arrivalQueue.RemoveAt(i);
            }
        }
    }

    private void AdmitProgramToJobQueue(string path)
    {
        var loadResult = loader.ExtractHeader(path);

        if (ValidLoad(loadResult))
        {
            kernel.VerboseLog("Admitting " + path + " to job queue");
            kernel.RegisterPCB(loadResult.Info!);
        }
    }

    private bool ValidLoad(LoadResult loadResult)
    {
        bool valid = loadResult.Success;

        if (loadResult.Error != null)
        {
            LogError(loadResult.Error!.Value);
        }

        if (loadResult.Info == null)
        {
            LogError(ErrorCode.InvalidLoadInfo);
            return false;
        }

        var addressLowerBound = loadResult.Info.LoaderAddress;
        var addressUpperBound = loadResult.Info.LoaderAddress + loadResult.Info.BSize - 1;

        if (kernel.UnderMemoryBounds(addressLowerBound))
        {
            LogError(ErrorCode.InvalidLoaderAddress);
            valid = false;
        }

        if (kernel.OverMemoryBounds(addressUpperBound))
        {
            LogError(ErrorCode.ProgramExceedsMemory);
            valid = false;
        }

        if (kernel.MemoryOverlap(addressLowerBound, addressUpperBound))
        {
            LogError(ErrorCode.MemoryOverlap);
            valid = false;
        }

        return valid;
    }

    public void LS()
    {
        foreach (var file in Directory.GetFiles(".", "*.osx"))
        {
            Console.WriteLine(Path.GetFileName(file));
        }
    }
}
