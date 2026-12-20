#nullable enable
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace IPA.Utilities.Async
{
    /// <summary>
    /// A task scheduler that runs tasks on the Unity main thread via coroutines.
    /// </summary>
    public class UnityMainThreadTaskScheduler : TaskScheduler
    {
        /// <summary>
        /// Gets the default main thread scheduler that is managed by BSIPA.
        /// </summary>
        /// <value>a scheduler that is managed by BSIPA</value>
        public static new UnityMainThreadTaskScheduler Default { get; } = new UnityMainThreadTaskScheduler();
        /// <summary>
        /// Gets a factory for creating tasks on <see cref="Default"/>.
        /// </summary>
        /// <value>a factory for creating tasks on the default scheduler</value>
        public static TaskFactory Factory { get; } = new TaskFactory(Default);

        private readonly ConcurrentQueue<QueueItem> tasks = new();
        private static readonly ConditionalWeakTable<Task, QueueItem> itemTable = new();

        private sealed class QueueItem(Task? task, Action? action)
        {
            public Task? Task = task;
            public readonly Action? Action = action;
        }

        /// <summary>
        /// Gets whether or not this scheduler is currently executing tasks.
        /// </summary>
        /// <value><see langword="true"/> if the scheduler is running, <see langword="false"/> otherwise</value>
        public bool IsRunning { get; private set; } = false;

        private static readonly TimeSpan YieldAfterTime = TimeSpan.FromMilliseconds(0.5);

        /// <summary>
        /// When used as a Unity coroutine, runs the scheduler. Otherwise, this is an invalid call.
        /// </summary>
        /// <exception cref="InvalidOperationException">if the scheduler is already running</exception>
        public IEnumerator Coroutine()
        {
            if (IsRunning)
                throw new InvalidOperationException("Scheduler already running");

            IsRunning = true;
            var sw = new Stopwatch();
            try
            {
                while (true)
                {
                    yield return null;
                    if (tasks.IsEmpty) continue;
                    sw.Restart();
                    for (int i = 0; i < 64 && sw.Elapsed < YieldAfterTime && tasks.TryDequeue(out var item); i++)
                    {
                        if (item.Task is { } task) TryExecuteTask(task);
                        item.Action?.Invoke();
                    }
                }
            }
            finally
            {
                IsRunning = false;
            }
        }

        protected override IEnumerable<Task> GetScheduledTasks()
            => [.. tasks.Select(q => q.Task).NonNull()];

        /// <summary>
        /// Queues a given <see cref="Task"/> to this scheduler. The <see cref="Task"/> <i>must</i> be
        /// scheduled for this <see cref="TaskScheduler"/> by the runtime.
        /// </summary>
        /// <param name="task">the <see cref="Task"/> to queue</param>
        protected override void QueueTask(Task task)
        {
            var item = new QueueItem(task, null);
            itemTable.Add(task, item);
            tasks.Enqueue(item);
        }

        internal void QueueAction(Action action)
            => tasks.Enqueue(new(null, action));

        /// <summary>
        /// Runs the task inline if the current thread is the Unity main thread.
        /// </summary>
        /// <param name="task">the task to attempt to execute</param>
        /// <param name="taskWasPreviouslyQueued">whether the task was previously queued to this scheduler</param>
        /// <returns><see langword="false"/> if the task could not be run, <see langword="true"/> if it was</returns>
        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued)
        {
            if (!UnityGame.OnMainThread) return false;

            if (taskWasPreviouslyQueued)
            {
                if (!itemTable.TryGetValue(task, out var item) || item.Task == null) return false;
                item.Task = null;
            }

            return TryExecuteTask(task);
        }
    }
}
