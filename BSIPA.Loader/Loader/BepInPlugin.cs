using BepInEx;
using IPA.Utilities;
using System;
using System.IO;

namespace IPA.Loader.Loader
{
    [BepInEx.BepInPlugin("xlzs0.BSIPA.Loader", "BSIPA.Loader", "0.0.1")]
    public class BepInPlugin : BaseUnityPlugin
    {
        protected BepInPlugin()
        {
            try
            {
                EnsureDirectories();

                var timer = System.Diagnostics.Stopwatch.StartNew();
                LibLoader.Configure();
                Logger.LogInfo($"[Timing] Library indexing: {timer.Elapsed.TotalMilliseconds:F1} ms");

                PluginLoader.Load();

                // hacky hack from IPA.Injector
                new UnityEngine.GameObject("IPA_PluginManagerSpawner").AddComponent<LoadOnDestroy>();
            }
            catch (Exception ex)
            {
                Logger.LogFatal("Fatal error trying to load BSIPA");
                Logger.LogFatal(ex);
            }
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(UnityGame.UserDataPath))
                Directory.CreateDirectory(UnityGame.UserDataPath);

            if (!Directory.Exists(UnityGame.PluginsPath))
                Directory.CreateDirectory(UnityGame.PluginsPath);

            if (!Directory.Exists(UnityGame.NativeLibraryPath))
                Directory.CreateDirectory(UnityGame.NativeLibraryPath);

            if (!Directory.Exists(UnityGame.LibraryPath))
                Directory.CreateDirectory(UnityGame.LibraryPath);
        }

        internal class LoadOnDestroy : UnityEngine.MonoBehaviour
        {
            protected void OnDestroy() => PluginComponent.Create();
        }
    }
}
