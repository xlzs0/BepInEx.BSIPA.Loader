using BepInEx.Logging;
using System;
using System.Collections.Generic;

namespace IPA.Logging
{
    /// <summary>
    /// The default (and standard) <see cref="Logger"/> implementation.
    /// </summary>
    /// <remarks>
    /// This logger supports child loggers. Use <see cref="LoggerExtensions.GetChildLogger"/> to safely get a child.
    /// </remarks>
    public class StandardLogger : Logger
    {
        private readonly string logName;

        protected ManualLogSource BepInExLogger { get; set; }

        private readonly Dictionary<string, StandardLogger> children = [];

        private StandardLogger(StandardLogger parent, string subName)
        {
            logName = $"{parent.logName}/{subName}";
            BepInExLogger = BepInEx.Logging.Logger.CreateLogSource(logName);
        }

        internal StandardLogger(string name)
        {
            logName = name;
            BepInExLogger = BepInEx.Logging.Logger.CreateLogSource(name);
        }

        /// <param name="name"></param>
        /// <returns>a child <see cref="StandardLogger"/> with the given sub-name</returns>
        internal StandardLogger GetChild(string name)
        {
            if (!children.TryGetValue(name, out var child))
            {
                child = new StandardLogger(this, name);
                children.Add(name, child);
            }

            return child;
        }

        /// <summary>
        /// Logs a specific message at a given level.
        /// </summary>
        /// <param name="level">the message level</param>
        /// <param name="message">the message to log</param>
        public override void Log(Level level, string message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            BepInExLogger.Log(ConvertToBepInExLogLevel(level), message);
        }

        internal static BepInEx.Logging.LogLevel ConvertToBepInExLogLevel(Level ipaLogLevel)
        {
            return ipaLogLevel switch
            {
                Level.None => BepInEx.Logging.LogLevel.None,
                Level.Trace => BepInEx.Logging.LogLevel.None,
                Level.Debug => BepInEx.Logging.LogLevel.Debug,
                Level.Info => BepInEx.Logging.LogLevel.Info,
                Level.Notice => BepInEx.Logging.LogLevel.Message,
                Level.Warning => BepInEx.Logging.LogLevel.Warning,
                Level.Error => BepInEx.Logging.LogLevel.Error,
                Level.Critical => BepInEx.Logging.LogLevel.Fatal,
                _ => BepInEx.Logging.LogLevel.None
            };
        }
    }

    /// <summary>
    /// A class providing extensions for various loggers.
    /// </summary>
    public static class LoggerExtensions
    {
        /// <summary>
        /// Gets a child logger, if supported. Currently the only defined and supported logger is <see cref="StandardLogger"/>, and most plugins will only ever receive this anyway.
        /// </summary>
        /// <param name="logger">the parent <see cref="Logger"/></param>
        /// <param name="name">the name of the child</param>
        /// <returns>the child logger</returns>
        public static Logger GetChildLogger(this Logger logger, string name)
        {
            if (logger is StandardLogger standardLogger)
                return standardLogger.GetChild(name);

            throw new InvalidOperationException();
        }
    }
}