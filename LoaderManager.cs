using System;
using System.IO;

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
    public void SubmitPrograms(List<(string path, int arrival)> programs) 
    {
        foreach (var (path, arrival) in programs)
        {
            arrivalQueue.Add(new ProgramArrival(path, arrival));
        }
    }

    public void AdmitArrivals(int tickCount)
    {
        var arrivals = arrivalQueue
            .Where(process => process.ArrivalTime <= tickCount)
            .ToList();

        foreach (var arrival in arrivals)
        {
            var path = arrival.Path;
            var loadResult = loader.ExtractHeader(path);
            if (!ValidLoad(loadResult))
                continue;
            
            var PCB = kernel.RegisterPCB(loadResult.Info!);
            PCB.ArrivalTime = kernel.TickCount();
            kernel.LogProcess($"Program {PCB.path} arrived");
            arrivalQueue.Remove(arrival);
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
        while (nextPCB != PCB.Null)
        {
            kernel.LogProcess("Process " + nextPCB.PID + " loading");
            loader.LoadProgram(nextPCB, kernel.WriteToMemory);
            kernel.CoreDump(nextPCB, VerboseLevel.Debug);
            kernel.SetStatus(nextPCB, ProgramStatus.Ready);
            nextPCB = kernel.GetNextJob();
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
