#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using IPA.Utilities;
using IPA.Utilities.Async;

[assembly: InternalsVisibleTo(IPA.Config.Stores.GeneratedStore.AssemblyVisibilityTarget)]

namespace IPA.Config.Stores
{
    internal static partial class GeneratedStoreImpl
    {
        public static T Create<T>() where T : class => (T)Create(typeof(T));

        public static IGeneratedStore Create(Type type) => Create(type, null);

        private static readonly MethodInfo CreateGParent =
            typeof(GeneratedStoreImpl).GetMethod(nameof(Create), BindingFlags.NonPublic | BindingFlags.Static, null,
                                             CallingConventions.Any, [ typeof(IGeneratedStore) ], []);
        internal static T Create<T>(IGeneratedStore? parent) where T : class => (T)Create(typeof(T), parent);

        private static IGeneratedStore Create(Type type, IGeneratedStore? parent)
            => generatedCreators.GetOrAdd(type, MakeCreator)(parent);

        private static readonly SingleCreationValueCache<Type, GeneratedStoreCreator> generatedCreators = new();

        internal const string GeneratedAssemblyName = "IPA.Config.Generated";

        private static readonly ModuleBuilder Module = AppDomain.CurrentDomain
            .DefineDynamicAssembly(new AssemblyName(GeneratedAssemblyName), AssemblyBuilderAccess.Run)
            .DefineDynamicModule(GeneratedAssemblyName);

        private static readonly Dictionary<Type, Dictionary<Type, FieldInfo>> TypeRequiredConverters = [];
        private static void CreateAndInitializeConvertersFor(Type type, IEnumerable<SerializedMemberInfo> structure)
        {
            if (!TypeRequiredConverters.TryGetValue(type, out var converters))
            {
                var converterFieldType = Module.DefineType($"{type.FullName}<Converters>",
                    TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Abstract | TypeAttributes.AnsiClass); // a static class

                var uniqueConverterTypes = structure.Where(m => m.HasConverter)
                    .Select(m => m.Converter).NonNull().Distinct().ToArray();
                converters = new Dictionary<Type, FieldInfo>(uniqueConverterTypes.Length);

                foreach (var convType in uniqueConverterTypes)
                {
                    var field = converterFieldType.DefineField($"<converter>_{convType}", convType,
                        FieldAttributes.FamORAssem | FieldAttributes.InitOnly | FieldAttributes.Static);
                    converters.Add(convType, field);
                }

                var cctor = converterFieldType.DefineConstructor(MethodAttributes.Static, CallingConventions.Standard, Type.EmptyTypes);
                {
                    var il = cctor.GetILGenerator();

                    foreach (var kvp in converters)
                    {
                        var typeCtor = kvp.Key.GetConstructor(Type.EmptyTypes);
                        il.Emit(OpCodes.Newobj, typeCtor);
                        il.Emit(OpCodes.Stsfld, kvp.Value);
                    }

                    il.Emit(OpCodes.Ret);
                }

                TypeRequiredConverters.Add(type, converters);

                _ = converterFieldType.CreateType();
            }

            foreach (var member in structure)
            {
                if (!member.HasConverter) continue;
                member.ConverterField = converters[member.Converter!];
            }
        }
    }
}
