using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;
using Logger = IPA.Logging.Logger;

namespace IPA.Loader.Composite
{
    internal class CompositeBSPlugin(IEnumerable<PluginExecutor> plugins)
    {
        private readonly IEnumerable<PluginExecutor> plugins = plugins;

        private delegate Task CompositeCall(PluginExecutor plugin);

        private void Invoke(CompositeCall callback, [CallerMemberName] string method = "")
        {
            foreach (var plugin in plugins)
            {
                try
                {
                    if (plugin != null)
                    {
                        var timer = method == nameof(OnEnable) ? System.Diagnostics.Stopwatch.StartNew() : null;
                        Task task;
                        try
                        {
                            task = callback(plugin);
                        }
                        finally
                        {
                            if (timer != null && timer.ElapsedMilliseconds >= 50)
                                Logger.Loader.Info($"[Timing] OnEnable {plugin.Metadata.Name}: {timer.Elapsed.TotalMilliseconds:F1} ms");
                        }
                        task.ContinueWith(t =>
                        {
                            Logger.Default.Error($"{plugin.Metadata.Name} {method}: {t.Exception!.InnerException}");
                        }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Default.Error($"{plugin.Metadata.Name} {method}: {ex}");
                }
            }
        }

        public void OnEnable()
            => Invoke(plugin => plugin.Enable());

        public void OnApplicationQuit() // do something useful with the Task that Disable gives us
             => Invoke(plugin => plugin.Disable());
    }
}