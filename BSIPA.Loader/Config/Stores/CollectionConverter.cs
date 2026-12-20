#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using IPA.Config.Data;

namespace IPA.Config.Stores.Converters
{
    /// <summary>
    /// A base class for all <see cref="ICollection{T}"/> type converters, providing most of the functionality.
    /// </summary>
    /// <typeparam name="T">the type of the items in the collection</typeparam>
    /// <typeparam name="TCollection">the instantiated type of collection</typeparam>
    public class CollectionConverter<T, TCollection>(ValueConverter<T> underlying) : ValueConverter<TCollection>
        where TCollection : ICollection<T?>
    {
        /// <summary>
        /// Creates a <see cref="CollectionConverter{T, TCollection}"/> using the default converter for the
        /// element type. Equivalent to calling <see cref="CollectionConverter{T, TCollection}.CollectionConverter(ValueConverter{T})"/>
        /// with <see cref="Converter{T}.Default"/>.
        /// </summary>
        /// <seealso cref="CollectionConverter{T, TCollection}.CollectionConverter(ValueConverter{T})"/>
        public CollectionConverter() : this(Converter<T>.Default) { }

        /// Gets the converter for the collection's value type.
        /// </summary>
        protected ValueConverter<T> BaseConverter { get; } = underlying;
        /// <summary>
        /// Creates a collection of type <typeparamref name="TCollection"/> using the <paramref name="size"/> and
        /// <paramref name="parent"/>.
        /// </summary>
        /// <param name="size">the initial size of the collecion</param>
        /// <param name="parent">the object that will own the new collection</param>
        /// <returns>a new instance of <typeparamref name="TCollection"/></returns>
        /// <seealso cref="ValueConverter{T}.FromValue(Value, object)"/>
        protected virtual TCollection Create(int size, object parent)
            => Activator.CreateInstance<TCollection>();
        /// <summary>
        /// Populates the colleciton <paramref name="col"/> with the deserialized values from <paramref name="list"/>
        /// with the parent <paramref name="parent"/>.
        /// </summary>
        /// <param name="col">the collection to populate</param>
        /// <param name="list">the values to populate it with</param>
        /// <param name="parent">the object that will own the new objects</param>
        /// <seealso cref="ValueConverter{T}.FromValue(Value, object)"/>
        protected void PopulateFromValue(TCollection col, List list, object parent)
        {
            if (list is null) throw new ArgumentNullException(nameof(list));
            foreach (var it in list)
                col.Add(BaseConverter.FromValue(it, parent));
        }
        /// <summary>
        /// Deserializes a <see cref="List"/> in <paramref name="value"/> into a new <typeparamref name="TCollection"/>
        /// owned by <paramref name="parent"/>.
        /// </summary>
        /// <param name="value">the <see cref="List"/> to convert to a <typeparamref name="TCollection"/></param>
        /// <param name="parent">the object that will own the resulting <typeparamref name="TCollection"/></param>
        /// <returns>a new <typeparamref name="TCollection"/> holding the deserialized content of <paramref name="value"/></returns>
        /// <seealso cref="ValueConverter{T}.FromValue(Value, object)"/>
        public override TCollection FromValue(Value? value, object parent)
        {
            if (value is not List list) throw new ArgumentException("Argument not a List", nameof(value));

            var col = Create(list.Count, parent);
            PopulateFromValue(col, list, parent);
            return col;
        }
        /// <summary>
        /// Serializes a <typeparamref name="TCollection"/> into a <see cref="List"/>.
        /// </summary>
        /// <param name="obj">the <typeparamref name="TCollection"/> to serialize</param>
        /// <param name="parent">the object owning <paramref name="obj"/></param>
        /// <returns>the <see cref="List"/> that <paramref name="obj"/> was serialized into</returns>
        /// <seealso cref="ValueConverter{T}.ToValue(T, object)"/>
        public override Value? ToValue(TCollection? obj, object parent)
            => Value.From(obj.Select(t => BaseConverter.ToValue(t, parent)));
    }

    /// <summary>
    /// A <see cref="CollectionConverter{T, TCollection}"/> for a <see cref="List{T}"/>.
    /// </summary>
    /// <typeparam name="T">the element type of the <see cref="List{T}"/></typeparam>
    /// <seealso cref="CollectionConverter{T, TCollection}"/>
    public class ListConverter<T> : CollectionConverter<T, List<T?>>
    {
        /// <summary>
        /// Creates an <see cref="ListConverter{T}"/> using the default converter for <typeparamref name="T"/>.
        /// </summary>
        /// <seealso cref="CollectionConverter{T, TCollection}.CollectionConverter()"/>
        public ListConverter() : base() { }
        /// <summary>
        /// Creates an <see cref="ListConverter{T}"/> using the specified underlying converter for values.
        /// </summary>
        /// <param name="underlying">the underlying <see cref="ValueConverter{T}"/> to use for the values</param>
        public ListConverter(ValueConverter<T> underlying) : base(underlying) { }
        /// <summary>
        /// Creates a new <see cref="List{T}"/> for deserialization.
        /// </summary>
        /// <param name="size">the size to initialize it to</param>
        /// <param name="parent">the object that will own the new object</param>
        /// <returns>the new <see cref="List{T}"/></returns>
        protected override List<T?> Create(int size, object parent)
            => new(size);
    }
}
