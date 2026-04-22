using System.Data;
using static VM.IPCRequest;
namespace VM
{
    public class IPCManager
    {
        private readonly Kernel kernel;

        private readonly Dictionary<string, IWaitable> waitables = [];
        private readonly Dictionary<string, HashSet<int>> linked = [];
        private readonly HashSet<string> toRelease = [];
        public IPCManager(Kernel kernel)
        {
            this.kernel = kernel;
        }


        public IKernelResult HandleRequest(IPCRequest request)
        {
            switch (request)
            {
                case CreateSemaphore r:
                {
                    if (waitables.ContainsKey(r.Key))
                    {
                        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.UnavailableIPCKey, kernel.TickCount(), $"Key {r.Key} already in use", r.PID));
                        return KernelResult.Fail();
                    }

                    var sem = new KernelSemaphore(r.InitialCount);
                    waitables[r.Key] = sem;
                    Link(r.Key, r.PID);
                    kernel.Request(new IORequest.ConnectWaitable(sem));
                    kernel.Log(LogCatalog.SemaphoreCreated(r.PID, r.InitialCount, r.Key));
                    return KernelResult.Ok();
                }
                case CreateMutex r:
                {
                    if (waitables.ContainsKey(r.Key))
                    {
                        kernel.LogError(new ErrorInfo(ErrorCode: ErrorCode.UnavailableIPCKey, kernel.TickCount(), $"Key {r.Key} already in use", r.PID));
                        return KernelResult.Fail();
                    }

                    var mutex = new KernelMutex();
                    waitables[r.Key] = mutex;
                    Link(r.Key,r.PID);
                    kernel.Request(new IORequest.ConnectWaitable(mutex));
                    kernel.Log(LogCatalog.MutexCreated(r.PID, r.Key));
                    return KernelResult.Ok();
                }
                case Wait r:
                {
                    if (!waitables.TryGetValue(r.Key, out var waitable))
                        return KernelResult.Fail();

                    Link(r.Key,r.PCB.PID);

                    switch (waitable)
                    {
                        case KernelSemaphore sem:
                            WaitSem(r, sem);
                            break;
                        case KernelMutex mutex:
                            LockMutex(r, mutex);
                            break;
                    }

                    return KernelResult.Ok();
                }
                case Signal r:
                {
                    if (!waitables.TryGetValue(r.Key, out var waitable))
                        return KernelResult.Fail();

                    Link(r.Key, r.PCB.PID);

                    switch (waitable)
                    {
                        case KernelSemaphore sem:
                            SignalSem(r, sem);
                            break;
                        case KernelMutex mutex:
                            UnlockMutex(r, mutex);
                            break;
                    }

                    return KernelResult.Ok();
                }
                case Release r:
                {
                    if (!waitables.TryGetValue(r.Key, out var _))
                        return KernelResult.Ok();

                    toRelease.Add(r.Key);
                    Unlink(r.Key, r.PCB.PID);

                    return KernelResult.Ok();
                }
                case GetState r:
                    return KernelResult<Dictionary<string, IWaitable>>.Ok(new Dictionary<string, IWaitable>(waitables));

                case GetLinked r:
                    return KernelResult<Dictionary<string, HashSet<int>>>.Ok(new Dictionary<string, HashSet<int>>(linked));
                default:
                    return KernelResult.Fail();
            }
        }

        public void UnlinkProcess(PCB PCB)
        {
            foreach (var key in linked.Keys)
            {
                Unlink(key, PCB.PID);
            }
        }

        private void Link(string key, int pid)
        {
            if (!linked.ContainsKey(key))
                linked[key] = [];
            linked[key].Add(pid);
        }

        private void Unlink(string key, int pid)
        {
            if (!linked.TryGetValue(key, out HashSet<int>? value))
                return;
            value.Remove(pid);
            if (toRelease.Contains(key) && value.Count == 0)
                Release(key);
        }

        private void Release(string key)
        {
            waitables.Remove(key);
            linked.Remove(key);
            toRelease.Remove(key);
        }

        private void WaitSem(IPCRequest.Wait r, KernelSemaphore sem)
        {
            var acquired = sem.TryAcquire();
            if (!acquired)
            {
                kernel.Request(new IORequest.Wait(r.PCB, sem));
            }

            kernel.Log(LogCatalog.SemaphoreWait(r.PCB.PID, acquired, r.Key));
        }

        private void SignalSem(IPCRequest.Signal r, KernelSemaphore sem)
        {
            var immediateAccquire = sem.Signal();
            kernel.Log(LogCatalog.SemaphoreSignal(r.PCB.PID, immediateAccquire, r.Key));
        }

        private void LockMutex(IPCRequest.Wait r, KernelMutex mutex)
        {
            var acquired = mutex.TryLock(r.PCB);
            if (!acquired)
            {
                kernel.Request(new IORequest.Wait(r.PCB, mutex));
            }

            kernel.Log(LogCatalog.MutexLock(r.PCB.PID, acquired, r.Key));
        }

        private void UnlockMutex(IPCRequest.Signal r, KernelMutex mutex)
        {
            var relocked = mutex.Unlock(r.PCB);
            kernel.Log(LogCatalog.MutexUnlock(r.PCB.PID, relocked, r.Key));
        }
    }
}