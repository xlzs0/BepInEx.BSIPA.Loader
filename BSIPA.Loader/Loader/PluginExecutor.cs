using IPA.Logging;
using IPA.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace IPA.Loader
{
    internal class PluginExecutor
    {
        public PluginMetadata Metadata { get; }

        public PluginExecutor(PluginMetadata meta)
        {
            Metadata = meta;
            if (meta.IsSelf || meta.IsBare)
            {
                CreatePlugin = m => null;
                LifecycleEnable = o => Task.WhenAll();
                LifecycleDisable = o => Task.WhenAll();
            }
            else
                PrepareDelegates();
        }


        private object Instance { get; set; } = null;
        private Func<PluginMetadata, object> CreatePlugin { get; set; }
        private Func<object, Task> LifecycleEnable { get; set; }
        private Func<object, Task> LifecycleDisable { get; set; }

        public void Create()
        {
            if (Instance != null) return;
            Instance = CreatePlugin(Metadata);
        }

        public Task Enable() => LifecycleEnable(Instance);
        public Task Disable() => LifecycleDisable(Instance);

        private void PrepareDelegates()
        {
            PluginLoader.Load(Metadata);
            var type = Metadata.Assembly.GetType(Metadata.PluginType.FullName);

            CreatePlugin = MakeCreateFunc(type);
            LifecycleEnable = MakeLifecycleEnableFunc(type, Metadata.Name);
            LifecycleDisable = MakeLifecycleDisableFunc(type, Metadata.Name);
        }

        private static Func<PluginMetadata, object> MakeCreateFunc(Type type)
        {
            var ctor = type.GetConstructors().SingleOrDefault(c => c.IsDefined(typeof(InitAttribute), false));
            bool useDefaultCtor = ctor == null;

            ctor ??= type.GetConstructor(Type.EmptyTypes) ?? throw new InvalidOperationException($"{type.FullName} does not expose a public default constructor and has no constructors marked [Init]");

            var initMethods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Select(m => (m, attr: m.GetCustomAttribute<InitAttribute>()))
                .NonNull(t => t.attr)
                .Select(t => t.m)
                .ToArray();

            foreach (var method in initMethods)
            {
                if (method.GetCustomAttributes(typeof(IEdgeLifecycleAttribute), false).Length != 0)
                    throw new InvalidOperationException($"Method {method} on {type.FullName} has both an [Init] attribute and a lifecycle attribute.");
            }

            var metaParam = Expression.Parameter(typeof(PluginMetadata), "meta");
            var objVar = Expression.Variable(type, "objVar");
            var persistVar = Expression.Variable(typeof(object), "persistVar");

            var ctorExpression = useDefaultCtor ? Expression.New(ctor) : PluginInitInjector.InjectedCallExpr(ctor.GetParameters(), metaParam, persistVar, es => Expression.New(ctor, es));

            List<Expression> body = [
                Expression.Assign(objVar, ctorExpression),
                ..initMethods.Select(m => PluginInitInjector.InjectedCallExpr(m.GetParameters(), metaParam, persistVar, es => Expression.Call(objVar, m, es))),
                Expression.Convert(objVar, typeof(object))
            ];

            return Expression.Lambda<Func<PluginMetadata, object>>(Expression.Block([ objVar, persistVar ], body), metaParam).Compile();
        }

        private static Func<object, Task> MakeLifecycleFunc(Type type, string name, EdgeLifecycleType lifecycleType, string attributeDescription)
        {
            bool noEnableDisable = type.GetCustomAttribute<NoEnableDisableAttribute>() is not null;

            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Select(m => (Method: m, Attrs: m.GetCustomAttributes(typeof(IEdgeLifecycleAttribute), false).Cast<IEdgeLifecycleAttribute>()))
                .Where(t => t.Attrs.Any(a => a.Type == lifecycleType))
                .Select(t => t.Method)
                .ToArray();

            if (methods.Length == 0)
            {
                if (!noEnableDisable)
                    Logger.Loader.Notice($"Plugin {name} has no methods marked {attributeDescription}. Is this intentional?");

                return _ => Task.WhenAll();
            }

            var taskMethods = new List<MethodInfo>();
            var nonTaskMethods = new List<MethodInfo>();

            foreach (var m in methods)
            {
                if (m.GetParameters().Length > 0)
                    throw new InvalidOperationException($"Method {m} on {type.FullName} is marked {attributeDescription} and has parameters.");

                if (typeof(Task).IsAssignableFrom(m.ReturnType))
                {
                    taskMethods.Add(m);
                }
                else if (m.ReturnType == typeof(void))
                {
                    nonTaskMethods.Add(m);
                }
                else
                {
                    Logger.Loader.Warn($"Method {m} on {type.FullName} is marked {attributeDescription} and returns a non-Task/non-void value. It will be ignored.");
                }
            }

            var objParam = Expression.Parameter(typeof(object), "obj");
            var instVar = Expression.Variable(type, "inst");

            List<Expression> body = [ Expression.Assign(instVar, Expression.Convert(objParam, type)), ..nonTaskMethods.Select(m => Expression.Call(instVar, m)) ];

            if (taskMethods.Count > 0)
            {
                var taskWhenAll = typeof(Task).GetMethod(nameof(Task.WhenAll), [ typeof(Task[]) ]);
                var taskArray = Expression.NewArrayInit(typeof(Task), taskMethods.Select(m => Expression.Convert(Expression.Call(instVar, m), typeof(Task))));
                body.Add(Expression.Call(taskWhenAll, taskArray));
            }
            else
            {
                Expression<Func<Task>> completedTaskDel = () => Task.WhenAll();
                body.Add(completedTaskDel.Body);
            }

            return Expression.Lambda<Func<object, Task>>(Expression.Block([instVar], body), objParam).Compile();
        }

        private static Func<object, Task> MakeLifecycleEnableFunc(Type type, string name)
            => MakeLifecycleFunc(type, name, EdgeLifecycleType.Enable, "[OnStart] or [OnEnable]");

        private static Func<object, Task> MakeLifecycleDisableFunc(Type type, string name)
            => MakeLifecycleFunc(type, name, EdgeLifecycleType.Disable, "[OnExit] or [OnDisable]");
    }
}