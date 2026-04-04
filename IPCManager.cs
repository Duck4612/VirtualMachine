namespace VM
{
    public class IPCManager
    {
        private readonly Kernel kernel;
        private readonly Dictionary<int, IWaitable> waitables = new();
        private int nextId = 1;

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
                    var sem = new KernelSemaphore(r.InitialCount);
                    int id = nextId++;
                    waitables[id] = sem;
                    kernel.Request(new IORequest.ConnectWaitable(sem));
                    return KernelResult<int>.Ok(id);
                }

                case IPCRequest.WaitSemaphore r:
                {
                    var sem = (KernelSemaphore)waitables[r.Id];
                    if (!sem.TryAcquire())
                    {
                        kernel.Request(new IORequest.Wait(r.PCB, sem));
                    }
                    return KernelResult.Ok();
                }

                case IPCRequest.SignalSemaphore r:
                {
                    var sem = (KernelSemaphore)waitables[r.Id];
                    sem.Release();
                    return KernelResult.Ok();
                }

                case IPCRequest.CreateMutex:
                {
                    var mutex = new Mutex();
                    int id = nextId++;
                    waitables[id] = mutex;
                    kernel.Request(new IORequest.ConnectWaitable(mutex));
                    return KernelResult<int>.Ok(id);
                }

                case IPCRequest.LockMutex r:
                {
                    var mutex = (Mutex)waitables[r.Id];
                    if (!mutex.TryLock(r.PCB))
                    {
                        kernel.Request(new IORequest.Wait(r.PCB, mutex));
                    }
                    return KernelResult.Ok();
                }

                case IPCRequest.UnlockMutex r:
                {
                    var mutex = (Mutex)waitables[r.Id];
                    mutex.Unlock(r.PCB);
                    return KernelResult.Ok();
                }

                default:
                    return KernelResult.Fail();
            }
        }
    }
}