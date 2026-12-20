using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using IPA.Config.Stores;
using IPA.Utilities;

namespace IPA.Config
{
    /// <summary>
    /// An abstraction of a config file on disk, which handles synchronizing between a memory representation and the
    /// disk representation.
    /// </summary>
    public class Config
    {
        /// <summary>
        /// Specifies a preferred config name, instead of using the plugin's name.
        /// </summary>
        [AttributeUsage(AttributeTargets.Parameter)]
        public sealed class NameAttribute(string name) : Attribute
        {
            /// <summary>
            /// The name to use for the config.
            /// </summary>
            /// <value>the name to use for the config</value>
            // ReSharper disable once UnusedAutoPropertyAccessor.Global
            public string Name { get; private set; } = name;
        }

        public static Config GetConfigFor(string configName, params string[] extensions)
        {
            var file = new FileInfo(Path.Combine(UnityGame.UserDataPath, configName + ".json"));
            return new Config(configName, file);
        }
        
        internal static Config GetConfigFor(string modName, ParameterInfo info)
        {
            return GetConfigFor(info.GetCustomAttribute<NameAttribute>()?.Name ?? modName);
        }

        /// <summary>
        /// Gets the name associated with this <see cref="Config"/> object.
        /// </summary>
        public string Name { get; }
        internal GeneratedStoreImpl.Impl Store { get; private set; }
        internal readonly FileInfo File;
        internal DateTime LastWriteUtc;

        internal void SetStore(GeneratedStoreImpl.Impl store)
        {
            if (Store != null)
                throw new InvalidOperationException($"{nameof(SetStore)} can only be called once");
            Store = store;
            store.Owner = this;
            ConfigRuntime.RegisterConfig(this);
        }

        /// <summary>
        /// Forces a synchronous load from disk.
        /// </summary>
        public void LoadSync() => LoadAsync().Wait();

        /// <summary>
        /// Forces an asynchronous load from disk.
        /// </summary>
        public Task LoadAsync() => ConfigRuntime.TriggerFileLoad(this);

        private Config(string name, FileInfo file)
        {
            Name = name;
            File = file;
        }
    }
}
