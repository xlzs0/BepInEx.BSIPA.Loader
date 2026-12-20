using IPA.Config;
using IPA.Loader.Composite;
using IPA.Utilities;
using IPA.Utilities.Async;
using UnityEngine;

namespace IPA.Loader
{
    internal class PluginComponent : MonoBehaviour
    {
        private CompositeBSPlugin bsPlugins;
        private bool quitting;
        public static PluginComponent Instance;
        private static bool initialized = false;

        internal static PluginComponent Create()
        {
            return Instance = new GameObject("IPA_PluginManager").AddComponent<PluginComponent>();
        }

        internal void Awake()
        {
            DontDestroyOnLoad(gameObject);

            if (initialized)
                return;

            UnityGame.SetMainThread();

            var timer = System.Diagnostics.Stopwatch.StartNew();
            PluginManager.Load();
            IPA.Logging.Logger.Loader.Info($"[Timing] PluginManager.Load: {timer.Elapsed.TotalMilliseconds:F1} ms");
            timer.Restart();

            bsPlugins = new(PluginManager.BSMetas);
            bsPlugins.OnEnable();
            IPA.Logging.Logger.Loader.Info($"[Timing] Plugin setup and OnEnable dispatch: {timer.Elapsed.TotalMilliseconds:F1} ms");

            var unitySched = UnityMainThreadTaskScheduler.Default;
            if (!unitySched.IsRunning)
                StartCoroutine(unitySched.Coroutine());

            initialized = true;
        }

        internal void Update()
        {
            var unitySched = UnityMainThreadTaskScheduler.Default;
            if (!unitySched.IsRunning)
                StartCoroutine(unitySched.Coroutine());
        }

        internal void OnDestroy()
        {
            if (!quitting)
            {
                Create();
            }
        }

        internal void OnApplicationQuit()
        {
            bsPlugins.OnApplicationQuit();

            ConfigRuntime.ShutdownRuntime();

            quitting = true;
        }
    }
}
