namespace MThreadPool;

public sealed class CustomThreadPool : IDisposable
{
    private sealed class FatalWorkerException : Exception
    {
        public FatalWorkerException(string message) : base(message) { }
    }

    private readonly object _lock = new();
    private readonly Queue<Action> _queue = new();
    private readonly List<Thread> _threads = new();
    private readonly int _minThreads;
    private readonly int _maxThreads;
    private readonly int _idleTimeoutMs;
    private readonly int _scaleUpQueueDepth;
    private readonly int _maxQueueWaitMs;

    private int _activeThreads;
    private int _runningTasks;
    private volatile bool _shutdown;
    private long _pendingCompletion;
    private DateTime _oldestPendingUtc = DateTime.UtcNow;
    private long _completedTasks;

    public event Action<string>? ErrorLogged; 

    public event Action<int>? WorkerStarted;
    public event Action<int>? WorkerStopped;
    public event Action? TaskQueued;
    public event Action? TaskCompleted;

    public CustomThreadPool(
        int minThreads,
        int maxThreads,
        int idleTimeoutMs = 500,
        int scaleUpQueueDepth = 2,
        int maxQueueWaitMs = 150)
    {
        if (minThreads < 1) throw new ArgumentOutOfRangeException(nameof(minThreads));
        if (maxThreads < minThreads) throw new ArgumentOutOfRangeException(nameof(maxThreads));

        _minThreads = minThreads;
        _maxThreads = maxThreads;
        _idleTimeoutMs = idleTimeoutMs;
        _scaleUpQueueDepth = Math.Max(1, scaleUpQueueDepth);
        _maxQueueWaitMs = Math.Max(1, maxQueueWaitMs);

        InitMinWorkers();
    }

    public int MinThreads => _minThreads;

    public int MaxThreads => _maxThreads;

    public int IdleTimeoutMs => _idleTimeoutMs;

    private void InitMinWorkers()
    {
        lock (_lock)
        {
            for (int i = 0; i < _minThreads; i++)
                SpawnWorkerLocked();
        }
    }

    public int ActiveThreads
    {
        get
        {
            lock (_lock) return _activeThreads;
        }
    }

    public int QueueLength
    {
        get
        {
            lock (_lock) return _queue.Count;
        }
    }

    public long CompletedTasks => Interlocked.Read(ref _completedTasks);

    public int RunningTasks => Volatile.Read(ref _runningTasks);

    public void QueueUserWorkItem(Action work)
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_shutdown, this);

            if (_queue.Count == 0)
                _oldestPendingUtc = DateTime.UtcNow;

            _queue.Enqueue(work);
            Interlocked.Increment(ref _pendingCompletion);

            TaskQueued?.Invoke();

            MaybeScaleUpLocked();
            Monitor.Pulse(_lock);
        }
    }

    public void QueueFatalDemoWorkItem(string message = "Демонстрационный сбой воркера")
    {
        QueueUserWorkItem(() => throw new FatalWorkerException(message));
    }

    public void WaitForIdle()
    {
        while (true)
        {
            lock (_lock)
            {
                if (_queue.Count == 0 && Volatile.Read(ref _pendingCompletion) == 0)
                    return;
            }

            Thread.Sleep(5);
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_shutdown) return;
            _shutdown = true;
            Monitor.PulseAll(_lock);
        }

        Thread[] copy;
        lock (_lock)
            copy = _threads.ToArray();

        foreach (var t in copy)
            t.Join();

        lock (_lock)
            _threads.Clear();
    }

    private void MaybeScaleUpLocked()
    {
        int depth = _queue.Count;
        double waitMs = (DateTime.UtcNow - _oldestPendingUtc).TotalMilliseconds;
        bool queuePressure = depth >= _scaleUpQueueDepth || waitMs >= _maxQueueWaitMs;

        if (queuePressure && _activeThreads < _maxThreads)
            SpawnWorkerLocked();
    }

    private void SpawnWorkerLocked()
    {
        _activeThreads++;
        var thread = new Thread(WorkerLoop) { IsBackground = true };

        _threads.Add(thread);
        thread.Start();
    }

    private void WorkerLoop()
    {
        int threadId = Thread.CurrentThread.ManagedThreadId;
        WorkerStarted?.Invoke(threadId);
        try
        {
            RunWorkerCore();
        }
        catch (Exception ex)
        {
            LogError($"Критический сбой рабочего потока: {ex}");
            lock (_lock)
            {
                if (_activeThreads > 0)
                    _activeThreads--;

                RemoveCurrentThreadLocked();

                if (!_shutdown && _activeThreads < _maxThreads)
                    SpawnWorkerLocked();
            }
        }
        finally
        {
            WorkerStopped?.Invoke(threadId);
        }
    }

    private void RunWorkerCore()
    {
        while (true)
        {
            Action? work = null;

            lock (_lock)
            {
                while (_queue.Count == 0 && !_shutdown)
                {
                    if (!Monitor.Wait(_lock, _idleTimeoutMs))
                    {
                        if (_activeThreads > _minThreads)
                        {
                            _activeThreads--;
                            RemoveCurrentThreadLocked();
                            return;
                        }
                    }
                }

                if (_queue.Count > 0)
                {
                    work = _queue.Dequeue();
                    if (_queue.Count > 0)
                        MaybeScaleUpLocked();
                }
            }

            if (work == null)
                continue;

            Interlocked.Increment(ref _runningTasks);
            try
            {
                work();
            }
            catch (Exception ex)
            {
                if (ex is FatalWorkerException)
                    throw;

                LogError($"Ошибка при выполнении задачи: {ex}");
            }
            finally
            {
                Interlocked.Decrement(ref _runningTasks);
                Interlocked.Decrement(ref _pendingCompletion);
                Interlocked.Increment(ref _completedTasks);

                TaskCompleted?.Invoke();
            }
        }
    }

    private void RemoveCurrentThreadLocked()
    {
        var current = Thread.CurrentThread;
        _threads.RemoveAll(t => ReferenceEquals(t, current));
    }

    private void LogError(string message)
    {
        ErrorLogged?.Invoke(message);
        //Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
    }
}
