#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;
using IPA.Logging;
using Mono.Cecil;
using IPA.Utilities;
using IPA.Loader.Loader;

namespace IPA.Loader
{
    internal class CecilLibLoader : BaseAssemblyResolver
    {
        private static readonly string CurrentAssemblyName = Assembly.GetExecutingAssembly().GetName().Name;
        private static readonly string CurrentAssemblyPath = Assembly.GetExecutingAssembly().Location;

        public override AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
        {
            LibLoader.SetupAssemblyFilenames();

            if (name.Name == CurrentAssemblyName || name.Name == "IPA.Loader" || name.Name == "BSIPA")
                return AssemblyDefinition.ReadAssembly(CurrentAssemblyPath, parameters);

            if (LibLoader.FilenameLocations.TryGetValue($"{name.Name}.dll", out var assemblyInfo))
            {
                if (File.Exists(assemblyInfo.Path))
                    return AssemblyDefinition.ReadAssembly(assemblyInfo.Path, parameters);
            }
            else if (LibLoader.FilenameLocations.TryGetValue($"{name.Name}.{name.Version}.dll", out assemblyInfo))
            {
                if (File.Exists(assemblyInfo.Path))
                    return AssemblyDefinition.ReadAssembly(assemblyInfo.Path, parameters);
            }

            return base.Resolve(name, parameters);
        }
    }

    internal static class LibLoader
    {
        internal static string LibraryPath => UnityGame.LibraryPath;
        internal static string NativeLibraryPath => UnityGame.NativeLibraryPath;
        internal static Dictionary<string, (string Path, Version Version)> FilenameLocations = null!;

        internal static void Configure()
        {
            SetupAssemblyFilenames(true);
            AppDomain.CurrentDomain.AssemblyResolve -= AssemblyLibLoader;
            AppDomain.CurrentDomain.AssemblyResolve += AssemblyLibLoader;
        }

        internal static void SetupAssemblyFilenames(bool force = false)
        {
            if (FilenameLocations == null || force)
            {
                FilenameLocations = [];

                var files = TraverseTree(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!)
                    .Concat(TraverseTree(LibraryPath, s => s != NativeLibraryPath))
                    .Concat(TraverseTree(UnityGame.PluginsPath));

                foreach (var fileInfo in files)
                {
                    if (!fileInfo.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        var assemblyName = AssemblyName.GetAssemblyName(fileInfo.FullName);
                        if (!FilenameLocations.TryGetValue(fileInfo.Name, out var assemblyInfo) || assemblyName.Version > assemblyInfo.Version)
                        {
                            FilenameLocations[fileInfo.Name] = (fileInfo.FullName, assemblyName.Version);
                        }
                        else
                        {
                            Logger.LibLoader.Notice($"Multiple instances of {fileInfo.Name} exist! Ignoring {fileInfo.FullName}");
                        }
                    }
                    catch (BadImageFormatException) { }
                }

                static void AddDirectoryToPath(string path)
                {
                    Environment.SetEnvironmentVariable("Path", path + Path.PathSeparator + Environment.GetEnvironmentVariable("Path"));
                }

                if (Directory.Exists(NativeLibraryPath))
                {
                    AddDirectoryToPath(NativeLibraryPath);
                    _ = TraverseTree(NativeLibraryPath, dir =>
                    { // this is a terrible hack for iterating directories
                        AddDirectoryToPath(dir); return true;
                    }).All(f => true); // force it to iterate all
                }
            }
        }

        public static Assembly? AssemblyLibLoader(object source, ResolveEventArgs e)
        {
            var asmName = new AssemblyName(e.Name);
            return LoadLibrary(asmName);
        }

        internal static Assembly? LoadLibrary(AssemblyName asmName)
        {
            if (asmName.Name == "BeatSaber.VisualTests.PlayTests")
            {
                return null;
            }

            Logger.LibLoader.Debug($"Resolving library {asmName}");

            SetupAssemblyFilenames();

            var testFile = $"{asmName.Name}.dll";
            Logger.LibLoader.Debug($"Looking for file {asmName.Name}.dll");

            if (asmName.Name == "IPA.Loader")
            {
                return typeof(BepInPlugin).Assembly;
            }

            if (FilenameLocations.TryGetValue(testFile, out var assemblyInfo))
            {
                Logger.LibLoader.Debug($"Found file {testFile} as {assemblyInfo.Path}");
                return LoadSafe(assemblyInfo.Path);
            }
            else if (FilenameLocations.TryGetValue(testFile = $"{asmName.Name}.{asmName.Version}.dll", out assemblyInfo))
            {
                Logger.LibLoader.Debug($"Found file {testFile} as {assemblyInfo.Path}");
                Logger.LibLoader.Warn($"File {testFile} should be renamed to just {asmName.Name}.dll");
                return LoadSafe(assemblyInfo.Path);
            }

            Logger.LibLoader.Critical($"No library {asmName} found");

            return null;
        }

        private static Assembly? LoadSafe(string path)
        {
            if (!File.Exists(path))
            {
                Logger.LibLoader.Critical($"{path} no longer exists!");
                return null;
            }

            return Assembly.LoadFrom(path);
        }


        // https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/file-system/how-to-iterate-through-a-directory-tree
        private static IEnumerable<FileInfo> TraverseTree(string root, Func<string, bool>? dirValidator = null)
        {
            dirValidator ??= s => true;

            var dirs = new Stack<string>(32);

            if (!Directory.Exists(root))
                throw new ArgumentException("Directory does not exist", nameof(root));
            dirs.Push(root);

            while (dirs.Count > 0)
            {
                string currentDir = dirs.Pop();
                string[] subDirs;
                try
                {
                    subDirs = Directory.GetDirectories(currentDir);
                }
                catch (UnauthorizedAccessException)
                { continue; }
                catch (DirectoryNotFoundException)
                { continue; }

                string[] files;
                try
                {
                    files = Directory.GetFiles(currentDir);
                }
                catch (UnauthorizedAccessException)
                { continue; }
                catch (DirectoryNotFoundException)
                { continue; }

                foreach (string str in subDirs)
                    if (dirValidator(str)) dirs.Push(str);

                foreach (string file in files)
                {
                    FileInfo nextValue;
                    try
                    {
                        nextValue = new FileInfo(file);
                    }
                    catch (FileNotFoundException)
                    { continue; }

                    yield return nextValue;
                }
            }
        }
    }
}
