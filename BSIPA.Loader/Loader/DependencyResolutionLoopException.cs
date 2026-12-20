using System;

namespace IPA.Loader
{
    internal sealed class DependencyResolutionLoopException : Exception
    {
        public DependencyResolutionLoopException(string message) : base(message)
        {
        }

        public DependencyResolutionLoopException(string message, Exception innerException) : base(message, innerException)
        {
        }

        public DependencyResolutionLoopException()
        {
        }
    }
}
