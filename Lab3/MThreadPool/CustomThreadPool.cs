using System;
using System.Collections.Generic;
using System.Threading;

namespace Lab3
{
    public class CustomThreadPool : IDisposable
    {
        private readonly Queue<Action> _taskQueue = new Queue<Action>();
        private readonly List<WorkerThread> _workers = new List<WorkerThread>();
        private readonly int _minThreads;
        private readonly int _maxThreads;
        private readonly TimeSpan _threadIdleTimeout;
        private readonly TimeSpan _taskWaitTimeout;
        private readonly object _syncRoot = new object();
        private readonly Semaphore _taskSemaphore;
        private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
        private readonly ManualResetEvent _taskAddedEvent = new ManualResetEvent(false);
        private readonly Timer _monitoringTimer;
        private readonly Timer _scalingTimer;
        private bool _disposed = false;
        private int _activeThreads = 0;
        private int _pendingTasks = 0;
        private int _totalTasksProcessed = 0;
        private int _threadsCreated = 0;
        private int _threadsDestroyed = 0;
        private int _peakThreadsUsed = 0;
        private int _peakQueueSize = 0;
        private readonly object _statsLock = new object();

        public int ActiveThreads => _activeThreads;
        public int PendingTasks => _pendingTasks;
        public int TotalTasksProcessed => _totalTasksProcessed;
        public int ThreadsCreated => _threadsCreated;
        public int ThreadsDestroyed => _threadsDestroyed;
        public int CurrentThreads => _workers.Count;

        public int PeakThreadsUsed
        {
            get
            {
                lock (_statsLock)
                    return _peakThreadsUsed;
            }
        }

        public int PeakQueueSize
        {
            get
            {
                lock (_statsLock)
                    return _peakQueueSize;
            }
        }

        public int MinThreads => _minThreads;
        public int MaxThreads => _maxThreads;

        public CustomThreadPool(
            int minThreads = 2,
            int maxThreads = 10,
            TimeSpan? threadIdleTimeout = null,
            TimeSpan? taskWaitTimeout = null)
        {
            if (minThreads < 1)
                throw new ArgumentException("Минимальное количество потоков должно быть больше 0", nameof(minThreads));

            if (maxThreads < minThreads)
                throw new ArgumentException("Максимальное количество потоков не может быть меньше минимального", nameof(maxThreads));

            _minThreads = minThreads;
            _maxThreads = maxThreads;
            _threadIdleTimeout = threadIdleTimeout ?? TimeSpan.FromSeconds(30);
            _taskWaitTimeout = taskWaitTimeout ?? TimeSpan.FromSeconds(5);

            _taskSemaphore = new Semaphore(0, int.MaxValue);

            for (int i = 0; i < _minThreads; i++)
            {
                CreateWorkerThread();
            }

            _monitoringTimer = new Timer(MonitoringCallback!, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
            _scalingTimer = new Timer(ScalingCallback!, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));

            LogMessage($"Пул потоков инициализирован. Минимум: {_minThreads}, Максимум: {_maxThreads}");
        }

        public void EnqueueTask(Action task)
        {
            if (task == null)
                throw new ArgumentNullException(nameof(task));

            if (_disposed)
                throw new ObjectDisposedException(nameof(CustomThreadPool));

            lock (_syncRoot)
            {
                _taskQueue.Enqueue(task);
                _pendingTasks++;

                lock (_statsLock)
                {
                    if (_pendingTasks > _peakQueueSize)
                        _peakQueueSize = _pendingTasks;
                }

                _taskAddedEvent.Set();

                try
                {
                    _taskSemaphore.Release();
                }
                catch (SemaphoreFullException)
                {
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            LogMessage("Начинаем остановку пула потоков...");

            _stopEvent.Set();
            _taskAddedEvent.Set();

            for (int i = 0; i < _workers.Count; i++)
            {
                try
                {
                    _taskSemaphore.Release();
                }
                catch (SemaphoreFullException)
                {
                }
            }

            _monitoringTimer?.Dispose();
            _scalingTimer?.Dispose();

            var allThreadsStopped = new ManualResetEvent(false);
            int remainingThreads = _workers.Count;

            foreach (var worker in _workers.ToArray())
            {
                if (worker.Thread.IsAlive)
                {
                    worker.Stop();

                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        if (worker.Thread.Join(1000))
                        {
                            Interlocked.Decrement(ref remainingThreads);
                            if (remainingThreads == 0)
                                allThreadsStopped.Set();
                        }
                    });
                }
                else
                {
                    Interlocked.Decrement(ref remainingThreads);
                }
            }

            allThreadsStopped.WaitOne(5000);

            lock (_syncRoot)
            {
                _taskQueue.Clear();
                _pendingTasks = 0;
            }

            _stopEvent.Dispose();
            _taskAddedEvent.Dispose();
            _taskSemaphore.Dispose();

            LogMessage($"Пул потоков остановлен. Всего обработано задач: {_totalTasksProcessed}");
        }

        public bool WaitAll(int timeoutMs = -1)
        {
            if (_disposed)
                return true;

            var allTasksCompleted = new ManualResetEvent(false);

            ThreadPool.QueueUserWorkItem(_ =>
            {
                while (!_disposed)
                {
                    lock (_syncRoot)
                    {
                        if (_pendingTasks == 0 && _activeThreads == 0)
                        {
                            allTasksCompleted.Set();
                            break;
                        }
                    }
                    Thread.Sleep(100);
                }
            });

            return allTasksCompleted.WaitOne(timeoutMs);
        }

        public string GetStatistics()
        {
            return $"Потоков: всего={CurrentThreads}, активно={ActiveThreads}, пик={PeakThreadsUsed} | " +
                   $"Задачи: в очереди={PendingTasks}, обработано={TotalTasksProcessed}, пик очереди={PeakQueueSize} | " +
                   $"Создано/уничтожено: {ThreadsCreated}/{ThreadsDestroyed}";
        }

        private void CreateWorkerThread()
        {
            if (_workers.Count >= _maxThreads)
                return;

            var worker = new WorkerThread(this, _threadIdleTimeout);

            lock (_syncRoot)
            {
                _workers.Add(worker);
                _threadsCreated++;

                lock (_statsLock)
                {
                    if (_workers.Count > _peakThreadsUsed)
                        _peakThreadsUsed = _workers.Count;
                }
            }

            var thread = new Thread(worker.WorkerMain)
            {
                IsBackground = true,
                Name = $"Worker-{_threadsCreated}"
            };

            worker.SetThread(thread);
            thread.Start();

            LogMessage($"Создан новый поток {thread.Name}. Всего потоков: {_workers.Count}");
        }

        private void RemoveWorkerThread(WorkerThread worker)
        {
            lock (_syncRoot)
            {
                if (_workers.Remove(worker))
                {
                    _threadsDestroyed++;
                    LogMessage($"Поток {worker.Thread?.Name} завершен. Активных потоков: {_workers.Count}");
                }
            }
        }

        private bool TryGetNextTask(out Action task, int timeoutMs)
        {
            task = null!;

            int waitResult = WaitHandle.WaitAny(new[] { _stopEvent, _taskAddedEvent }, timeoutMs);

            if (waitResult == 0 || _disposed)
                return false;

            lock (_syncRoot)
            {
                if (_taskQueue.Count > 0)
                {
                    task = _taskQueue.Dequeue();
                    _pendingTasks--;

                    if (_taskQueue.Count == 0)
                    {
                        _taskAddedEvent.Reset();
                    }

                    return true;
                }
            }

            return false;
        }

        private void MonitoringCallback(object state)
        {
            if (_disposed) return;
            Console.Write($"\r{GetStatistics()}");
        }

        private void ScalingCallback(object state)
        {
            if (_disposed) return;

            bool shouldCreateNewThread = false;

            lock (_syncRoot)
            {
                if (_pendingTasks > 0 && _workers.Count < _maxThreads)
                {
                    if (_activeThreads >= _workers.Count)
                    {
                        shouldCreateNewThread = true;
                    }
                    else
                    {
                        shouldCreateNewThread = true;
                    }
                }
            }

            if (shouldCreateNewThread)
            {
                CreateWorkerThread();
            }
        }

        private void LogMessage(string message)
        {
            Console.WriteLine();
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            Console.Write($"\r{GetStatistics()}");
        }

        private class WorkerThread
        {
            private readonly CustomThreadPool _pool;
            private readonly TimeSpan _idleTimeout;
            private Thread? _thread;
            private bool _isWorking = false;
            private DateTime _lastActivityTime;
            private bool _stopRequested = false;
            private readonly object _workerLock = new object();

            public Thread Thread => _thread!;
            public bool IsWorking
            {
                get
                {
                    lock (_workerLock)
                        return _isWorking;
                }
            }

            public WorkerThread(CustomThreadPool pool, TimeSpan idleTimeout)
            {
                _pool = pool;
                _idleTimeout = idleTimeout;
                _lastActivityTime = DateTime.Now;
            }

            public void SetThread(Thread thread)
            {
                _thread = thread;
            }

            public void Stop()
            {
                lock (_workerLock)
                {
                    _stopRequested = true;
                }

                _thread?.Interrupt();
            }

            public void WorkerMain()
            {
                while (!ShouldStop())
                {
                    try
                    {
                        if (_pool.TryGetNextTask(out Action task, 1000))
                        {
                            lock (_workerLock)
                            {
                                _isWorking = true;
                            }

                            Interlocked.Increment(ref _pool._activeThreads);
                            _lastActivityTime = DateTime.Now;

                            try
                            {
                                task?.Invoke();
                                Interlocked.Increment(ref _pool._totalTasksProcessed);
                            }
                            catch (Exception ex)
                            {
                                _pool.LogMessage($"Ошибка в задаче: {ex.Message}");
                            }
                            finally
                            {
                                lock (_workerLock)
                                {
                                    _isWorking = false;
                                }
                                Interlocked.Decrement(ref _pool._activeThreads);
                            }
                        }
                        else
                        {
                            if (!ShouldStop() && !_pool._disposed)
                            {
                                var idleTime = DateTime.Now - _lastActivityTime;

                                if (idleTime > _idleTimeout && _pool._workers.Count > _pool._minThreads)
                                {
                                    _pool.LogMessage($"Поток {_thread!.Name} завершается по простою ({idleTime.TotalSeconds:F1} сек)");
                                    break;
                                }
                            }
                        }
                    }
                    catch (ThreadInterruptedException)
                    {
                        if (ShouldStop())
                            break;
                    }
                    catch (ThreadAbortException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _pool.LogMessage($"Критическая ошибка в потоке {_thread!.Name}: {ex.Message}");

                        if (!_pool._disposed && !ShouldStop())
                        {
                            Thread.Sleep(1000);
                        }
                    }
                }

                _pool.RemoveWorkerThread(this);
            }

            private bool ShouldStop()
            {
                lock (_workerLock)
                {
                    return _stopRequested;
                }
            }
        }
    }
}