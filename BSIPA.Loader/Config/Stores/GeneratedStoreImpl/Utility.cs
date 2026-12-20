#nullable enable
using IPA.Config.Data;
using IPA.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Boolean = IPA.Config.Data.Boolean;

namespace IPA.Config.Stores
{
    internal static partial class GeneratedStoreImpl
    {
        #region Logs
        private static readonly MethodInfo LogErrorMethod = typeof(GeneratedStoreImpl).GetMethod(nameof(LogError), BindingFlags.NonPublic | BindingFlags.Static);
        internal static void LogError(Type? expected, Type? found, string message)
        {
            Logger.Config.Notice($"{message}{(expected == null ? "" : $" (expected {expected}, found {found?.ToString() ?? "null"})")}");
        }
        private static readonly MethodInfo LogWarningMethod = typeof(GeneratedStoreImpl).GetMethod(nameof(LogWarning), BindingFlags.NonPublic | BindingFlags.Static);
        internal static void LogWarning(string message)
        {
            Logger.Config.Warn(message);
        }
        private static readonly MethodInfo LogWarningExceptionMethod = typeof(GeneratedStoreImpl).GetMethod(nameof(LogWarningException), BindingFlags.NonPublic | BindingFlags.Static);
        internal static void LogWarningException(Exception exception)
        {
            Logger.Config.Warn(exception);
        }
        #endregion

        //private delegate LocalBuilder LocalAllocator(Type type, int idx = 0);

        private static LocalAllocator MakeLocalAllocator(ILGenerator il)
            => new(il);

        private readonly struct AllocatedLocal(LocalAllocator alloc, LocalBuilder builder) : IDisposable
        {
            internal readonly LocalAllocator allocator = alloc;
            public LocalBuilder Local { get; } = builder;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static implicit operator LocalBuilder(AllocatedLocal loc) => loc.Local;

            public readonly void Dealloc() => allocator?.Deallocate(this);
            public readonly void Dispose() => Dealloc();
        }

        private sealed class LocalAllocator(ILGenerator il)
        {
            private readonly ILGenerator ilSource = il;
            private readonly Dictionary<Type, Stack<LocalBuilder>> unallocatedLocals = [];

            private Stack<LocalBuilder> GetLocalListForType(Type type)
            {
                if (!unallocatedLocals.TryGetValue(type, out var list))
                    unallocatedLocals.Add(type, list = new Stack<LocalBuilder>());
                return list;
            }

            public AllocatedLocal Allocate(Type type)
            {
                var list = GetLocalListForType(type);
                if (list.Count < 1) list.Push(ilSource.DeclareLocal(type));
                return new(this, list.Pop());
            }

            public void Deallocate(AllocatedLocal loc)
            {
                Debug.Assert(loc.allocator == this);
                var list = GetLocalListForType(loc.Local.LocalType);
                list.Push(loc.Local);
            }
        }

        private static void EmitLoad(ILGenerator il, SerializedMemberInfo member, Action<ILGenerator> thisarg)
        {
            thisarg(il); // load this

            if (member.IsField)
                il.Emit(OpCodes.Ldfld, (FieldInfo)member.Member);
            else
            { // member is a property
                var prop = (PropertyInfo)member.Member;
                var getter = prop.GetGetMethod(true);
                if (getter is null || getter.IsPrivate)
                    throw new InvalidOperationException($"Property {member.Name} does not have a getter and is not ignored");

                il.Emit(OpCodes.Call, getter);
            }
        }

        private static void EmitStore(ILGenerator il, SerializedMemberInfo member, Action<ILGenerator> value, Action<ILGenerator> thisobj)
        {
            thisobj(il);
            value(il);

            if (member.IsField)
                il.Emit(OpCodes.Stfld, (FieldInfo)member.Member);
            else
            { // member is a property
                var prop = (PropertyInfo)member.Member;
                var setter = prop.GetSetMethod(true);
                if (setter is null || setter.IsPrivate)
                    throw new InvalidOperationException($"Property {member.Name} does not have a setter and is not ignored");

                il.Emit(OpCodes.Call, setter);
            }
        }

        private static void EmitWarnException(ILGenerator il, string v)
        {
            il.Emit(OpCodes.Ldstr, v);
            il.Emit(OpCodes.Call, LogWarningMethod);
            il.Emit(OpCodes.Call, LogWarningExceptionMethod);
        }

        private static void EmitLogError(ILGenerator il, string message, bool tailcall = false, Action<ILGenerator>? expected = null, Action<ILGenerator>? found = null)
        {
            expected ??= il => il.Emit(OpCodes.Ldnull);
            found ??= il => il.Emit(OpCodes.Ldnull);

            expected(il);
            found(il);
            il.Emit(OpCodes.Ldstr, message);
            if (tailcall) il.Emit(OpCodes.Tailcall);
            il.Emit(OpCodes.Call, LogErrorMethod);
        }

        private static readonly MethodInfo Type_GetTypeFromHandle = typeof(Type).GetMethod(nameof(Type.GetTypeFromHandle));
        private static void EmitTypeof(ILGenerator il, Type type)
        {
            il.Emit(OpCodes.Ldtoken, type);
            il.Emit(OpCodes.Call, Type_GetTypeFromHandle);
        }

        private static readonly Type IDisposable_t = typeof(IDisposable);
        private static readonly MethodInfo IDisposable_Dispose = IDisposable_t.GetMethod(nameof(IDisposable.Dispose));

        private static void EmitNumberConvertTo(ILGenerator il, Type to, Type from)
        {
            if (to == from) return;
            if (to == typeof(long) && from == typeof(int)) il.Emit(OpCodes.Conv_I8);
            else if (to == typeof(int) && from == typeof(long)) il.Emit(OpCodes.Conv_I4);
            else if (to == typeof(decimal) && from == typeof(float))
                il.Emit(OpCodes.Newobj, typeof(decimal).GetConstructor([typeof(float)]));
            else if (to == typeof(float) && from == typeof(decimal))
                il.Emit(OpCodes.Call, typeof(decimal).GetMethod(nameof(decimal.ToSingle)));
            else throw new NotSupportedException($"Cannot convert {from} to {to}");
        }

        private static void EmitCreateChildGenerated(ILGenerator il, Type childType, Action<ILGenerator> parentobj)
        {
            var method = CreateGParent.MakeGenericMethod(childType);
            parentobj(il);
            il.Emit(OpCodes.Call, method);
        }

        private static Type GetExpectedValueTypeForType(Type valT)
        {
            if (typeof(Value).IsAssignableFrom(valT)) // this is a Value subtype
                return valT;
            if (valT == typeof(string)) return typeof(Text);
            if (valT == typeof(bool)) return typeof(Boolean);
            if (valT == typeof(int) || valT == typeof(long)) return typeof(Integer);
            if (valT == typeof(float) || valT == typeof(decimal)) return typeof(FloatingPoint);
            if (typeof(IEnumerable).IsAssignableFrom(valT)) return typeof(List);
            return typeof(Map); // default for various objects
        }
    }
}
