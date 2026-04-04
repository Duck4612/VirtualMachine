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
                    return KernelResult.Fail();

                var sem = new KernelSemaphore(r.InitialCount);
                waitables[r.Key] = sem;

                kernel.Request(new IORequest.ConnectWaitable(sem));
                return KernelResult.Ok();
            }

            case IPCRequest.WaitSemaphore r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelSemaphore sem)
                    return KernelResult.Fail();

                if (!sem.TryAcquire())
                {
                    kernel.Request(new IORequest.Wait(r.PCB, sem));
                }

                return KernelResult.Ok();
            }

            case IPCRequest.SignalSemaphore r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelSemaphore sem)
                    return KernelResult.Fail();

                sem.Release();
                return KernelResult.Ok();
            }

            case IPCRequest.CreateMutex r:
            {
                if (waitables.ContainsKey(r.Key))
                    return KernelResult.Fail();

                var mutex = new KernelMutex();
                waitables[r.Key] = mutex;

                kernel.Request(new IORequest.ConnectWaitable(mutex));
                return KernelResult.Ok();
            }

            case IPCRequest.LockMutex r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelMutex mutex)
                    return KernelResult.Fail();

                if (!mutex.TryLock(r.PCB))
                {
                    kernel.Request(new IORequest.Wait(r.PCB, mutex));
                }

                return KernelResult.Ok();
            }

            case IPCRequest.UnlockMutex r:
            {
                if (!waitables.TryGetValue(r.Key, out var waitable) || waitable is not KernelMutex mutex)
                    return KernelResult.Fail();

                mutex.Unlock(r.PCB);
                return KernelResult.Ok();
            }

            default:
                return KernelResult.Fail();
        }
    }
}