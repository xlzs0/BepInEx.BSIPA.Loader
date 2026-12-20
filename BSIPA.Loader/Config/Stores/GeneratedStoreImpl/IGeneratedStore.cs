#nullable enable
using IPA.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Runtime.CompilerServices;
using System.IO;
using IPA.Config.Providers;
using IPA.Config.Data;

[assembly: InternalsVisibleTo(IPA.Config.Stores.GeneratedStore.AssemblyVisibilityTarget)]

namespace IPA.Config.Stores
{
    internal static partial class GeneratedStoreImpl
    {
        internal interface IGeneratedStore
        {
            Type Type { get; }
            IGeneratedStore Parent { get; }
            Impl Impl { get; }
            void OnReload();

            void Changed();
            IDisposable ChangeTransaction();

            Value Serialize();
            void Deserialize(Value val);
        }
        internal interface IGeneratedStore<T> : IGeneratedStore where T : class
        {
            void CopyFrom(T source, bool useLock);
        }
        internal class Impl(IGeneratedStore store)
        {
            private readonly IGeneratedStore generated = store;
            private long enteredTransactions;

            internal static ConstructorInfo Ctor = typeof(Impl).GetConstructor([ typeof(IGeneratedStore) ]);

            internal Config? Owner { get; set; }
            public ReaderWriterLockSlim WriteSyncObject { get; } = new();

            internal static MethodInfo ImplSignalChangedMethod = typeof(Impl).GetMethod(nameof(ImplSignalChanged));
            public static void ImplSignalChanged(IGeneratedStore s) => FindImpl(s)?.SignalChanged();
            public void SignalChanged()
            {
                if (Owner != null) ConfigRuntime.AddRequiresSave(Owner);
            }

            internal static MethodInfo ImplInvokeChangedMethod = typeof(Impl).GetMethod(nameof(ImplInvokeChanged));
            public static void ImplInvokeChanged(IGeneratedStore s) => FindImpl(s)?.InvokeChanged();
            public void InvokeChanged() => generated.Changed();

            internal static MethodInfo ImplTakeReadMethod = typeof(Impl).GetMethod(nameof(ImplTakeRead));
            public static void ImplTakeRead(IGeneratedStore s) => FindImpl(s)?.TakeRead();
            public void TakeRead()
            {
                if (!WriteSyncObject.IsWriteLockHeld)
                    WriteSyncObject.EnterReadLock();
            }

            internal static MethodInfo ImplReleaseReadMethod = typeof(Impl).GetMethod(nameof(ImplReleaseRead));
            public static void ImplReleaseRead(IGeneratedStore s) => FindImpl(s)?.ReleaseRead();
            public void ReleaseRead()
            {
                if (!WriteSyncObject.IsWriteLockHeld)
                    WriteSyncObject.ExitReadLock();
            }

            internal static MethodInfo ImplTakeWriteMethod = typeof(Impl).GetMethod(nameof(ImplTakeWrite));
            public static void ImplTakeWrite(IGeneratedStore s) => FindImpl(s)?.TakeWrite();
            public void TakeWrite() => WriteSyncObject.EnterWriteLock();

            internal static MethodInfo ImplReleaseWriteMethod = typeof(Impl).GetMethod(nameof(ImplReleaseWrite));
            public static void ImplReleaseWrite(IGeneratedStore s) => FindImpl(s)?.ReleaseWrite();
            public void ReleaseWrite() => WriteSyncObject.ExitWriteLock();

            internal static MethodInfo ImplChangeTransactionMethod = typeof(Impl).GetMethod(nameof(ImplChangeTransaction));
            public static IDisposable? ImplChangeTransaction(IGeneratedStore s, IDisposable nest) => FindImpl(s)?.ChangeTransaction(nest);
            // TODO: improve trasactionals so they don't always save in every case
            public IDisposable ChangeTransaction(IDisposable nest, bool takeWrite = true)
                => GetFreeTransaction().InitWith(this, nest, takeWrite && !WriteSyncObject.IsWriteLockHeld);

            private static ChangeTransactionObj GetFreeTransaction()
                => freeTransactionObjs.Count > 0 ? freeTransactionObjs.Pop()
                                                 : new ChangeTransactionObj();
            // TODO: maybe sometimes clean this?
            private static readonly Stack<ChangeTransactionObj> freeTransactionObjs = new();

            private sealed class ChangeTransactionObj : IDisposable
            {
                private readonly struct Data(Impl impl, bool takeWrite, IDisposable nest)
                {
                    public readonly Impl impl = impl;
                    public readonly bool ownsWrite = takeWrite;
                    public readonly IDisposable nested = nest;
                }

                private Data data;

                public ChangeTransactionObj InitWith(Impl impl, IDisposable nest, bool takeWrite)
                {
                    data = new Data(impl, takeWrite, nest);

                    _ = Interlocked.Increment(ref impl.enteredTransactions);
                    if (data.ownsWrite)
                        impl.TakeWrite();

                    return this;
                }

                public void Dispose() => Dispose(true);
                private void Dispose(bool addToStore)
                {
                    if (data.impl != null && Interlocked.Decrement(ref data.impl.enteredTransactions) == 0)
                    {
                        data.impl.InvokeChanged();
                    }
                    data.nested?.Dispose();
                    try
                    {
                        if (data.ownsWrite)
                            data.impl?.ReleaseWrite();
                    }
                    catch
                    {
                    }

                    data = default;

                    if (addToStore)
                        freeTransactionObjs.Push(this);
                }

                ~ChangeTransactionObj() => Dispose(false);
            }

            public static Impl? FindImpl(IGeneratedStore store)
            {
                while (store?.Parent != null) store = store.Parent; // walk to the top of the tree
                return store?.Impl;
            }

            public void ReadFrom(FileInfo file)
            {
                generated.Deserialize(JsonConfigProvider.Load(file));

                using var transaction = generated.ChangeTransaction();
                generated.OnReload();
            }

            public void WriteTo(FileInfo file) => JsonConfigProvider.Store(generated.Serialize(), file);
        }
    }
}
