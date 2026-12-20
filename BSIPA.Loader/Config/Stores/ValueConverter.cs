#nullable enable
using IPA.Config.Data;

namespace IPA.Config.Stores
{
    public abstract class ValueConverter<T>
    {
        /// <summary>
        /// Converts the given object to a <see cref="Value"/>.
        /// </summary>
        /// <param name="obj">the object to convert</param>
        /// <param name="parent">the owning object of <paramref name="obj"/></param>
        /// <returns>a representation of <paramref name="obj"/> as a <see cref="Value"/> structure</returns>
        public abstract Value? ToValue(T? obj, object parent);
        /// <summary>
        /// Converts the given <see cref="Value"/> to the object type handled by this converter.
        /// </summary>
        /// <param name="value">the <see cref="Value"/> to deserialize</param>
        /// <param name="parent">the object that will own the result</param>
        /// <returns>the deserialized object</returns>
        public abstract T? FromValue(Value? value, object parent);
    }
}
