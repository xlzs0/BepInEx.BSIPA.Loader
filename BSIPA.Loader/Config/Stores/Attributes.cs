#nullable enable
using IPA.Config.Stores.Converters;
using System;

namespace IPA.Config.Stores.Attributes
{
    /// <summary>
    /// Causes a field or property in an object being wrapped by <see cref="GeneratedStore.Generated{T}(Config, bool)"/> to be
    /// ignored during serialization and deserialization.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class IgnoreAttribute : Attribute { }

    /// <summary>
    /// Indicates that a field or property in an object being wrapped by <see cref="GeneratedStore.Generated{T}(Config, bool)"/>
    /// that would otherwise be nullable (i.e. a reference type or a <see cref="Nullable{T}"/> type) should never be null, and the
    /// member will be ignored if the deserialized value is <see langword="null"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class NonNullableAttribute : Attribute { }

    /// <summary>
    /// Indicates that a given field or property in an object being wrapped by <see cref="GeneratedStore.Generated{T}(Config, bool)"/>
    /// should be serialized and deserialized using the provided converter instead of the default mechanism.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class UseConverterAttribute : Attribute
    {
        /// <summary>
        /// Gets whether or not to use the default converter for the member type instead of the specified type.
        /// </summary>
        //[MemberNotNullWhen(false, nameof(ConverterType))]
        public bool UseDefaultConverterForType { get; }

        /// <summary>
        /// Gets the type of the converter to use.
        /// </summary>
        public Type? ConverterType { get; }

        /// <summary>
        /// Gets the target type of the converter if it is avaliable at instantiation time, otherwise
        /// <see langword="null"/>.
        /// </summary>
        public Type? ConverterTargetType { get; }

        /// <summary>
        /// Creates a new <see cref="UseConverterAttribute"/> specifying to use the default converter type for the target member.
        /// </summary>
        public UseConverterAttribute()
            => UseDefaultConverterForType = true;

        /// <summary>
        /// Creates a new <see cref="UseConverterAttribute"/> with a  given <see cref="ConverterType"/>.
        /// </summary>
        /// <param name="converterType">the type to assign to <see cref="ConverterType"/></param>
        public UseConverterAttribute(Type converterType)
        {
            if (converterType is null)
                throw new ArgumentNullException(nameof(converterType));

            UseDefaultConverterForType = false;
            ConverterType = converterType;

            for (var baseType = converterType.BaseType; baseType != null; baseType = baseType.BaseType)
            {
                if (!baseType.IsGenericType || baseType.GetGenericTypeDefinition() != typeof(ValueConverter<>))
                    continue;

                ConverterTargetType = baseType.GetGenericArguments()[0];
                return;
            }
            throw new ArgumentException("Type is not a value converter", nameof(converterType));
        }
    }
}