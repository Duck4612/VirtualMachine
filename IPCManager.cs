using VM;

public class IPCManager
{
    private readonly Kernel kernel;

    private readonly Dictionary<string, IWaitable> waitables = new();

    public IPCManager(Kernel kernel)
    {
        this.kernel = kernel;
    }

    public IKernelResult HandleRequest(IPCRequest request)
    {
        switch (request)
        {
            case IPCRequest.CreateSemaphore r:
            {
                if (waitables.ContainsKey(r.Key))
                {
                    kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.UnavailableIPCKey, kernel.TickCount(), $"Key {r.Key} already in use", r.RequestingPID));
                    return KernelResult.Fail();
                }
                    

                var sem = new KernelSemaphore(r.InitialCount);
                waitables[r.Key] = sem;

                kernel.Request(new IORequest.ConnectWaitable(sem));
                kernel.Log(LogCatalog.SemaphoreCreated(r.RequestingPID, r.InitialCount, r.Key));
                return KernelResult.Ok();
            }

            case IPCRequest.WaitSemaphore r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelSemaphore sem)
                    return KernelResult.Fail();

                var acquired = sem.TryAcquire();
                if (!acquired)
                {
                    kernel.Request(new IORequest.Wait(r.PCB, sem));
                }

                kernel.Log(LogCatalog.SemaphoreWait(r.PCB.PID, acquired, r.Key));

                return KernelResult.Ok();
            }

            case IPCRequest.SignalSemaphore r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelSemaphore sem)
                    return KernelResult.Fail();

                var immediateAccquire = sem.Release();
                kernel.Log(LogCatalog.SemaphoreSignal(r.RequestingPID, immediateAccquire, r.Key));
                return KernelResult.Ok();
            }

            case IPCRequest.CreateMutex r:
            {
                if (waitables.ContainsKey(r.Key))
                {
                    kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.UnavailableIPCKey, kernel.TickCount(), $"Key {r.Key} already in use", r.RequestingPID));
                    return KernelResult.Fail();
                }

                var mutex = new KernelMutex();
                waitables[r.Key] = mutex;

                kernel.Request(new IORequest.ConnectWaitable(mutex));
                kernel.Log(LogCatalog.MutexCreated(r.RequestingPID, r.Key));
                return KernelResult.Ok();
            }

            case IPCRequest.LockMutex r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelMutex mutex)
                    return KernelResult.Fail();

                var acquired = mutex.TryLock(r.PCB);
                if (!acquired)
                {
                    kernel.Request(new IORequest.Wait(r.PCB, mutex));
                }

                kernel.Log(LogCatalog.MutexLock(r.PCB.PID, acquired, r.Key));

                return KernelResult.Ok();
            }

            case IPCRequest.UnlockMutex r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelMutex mutex)
                    return KernelResult.Fail();

                var relocked = mutex.Unlock(r.PCB);
                kernel.Log(LogCatalog.MutexUnlock(r.PCB.PID, relocked, r.Key));
                return KernelResult.Ok();
            }

            default:
                return KernelResult.Fail();
        }
    }
}