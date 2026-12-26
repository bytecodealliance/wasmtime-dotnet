using System;
using System.Collections;
using System.Collections.Generic;

namespace Wasmtime.Components;

/// <summary>
/// A .NET type whose values can be the elements of a component list.
/// </summary>
internal abstract class ListElementType
{
    /// <summary>
    /// The supported types. Primitive types are held and marshalled as an array, the others as
    /// one <see cref="ComponentValue"/> per element.
    /// </summary>
    private static readonly ListElementType[] Types =
    {
        new PrimitiveElementType<sbyte>(ComponentValueKind.S8, ComponentValue.S8, value => value.AsS8()),
        new PrimitiveElementType<byte>(ComponentValueKind.U8, ComponentValue.U8, value => value.AsU8()),
        new PrimitiveElementType<short>(ComponentValueKind.S16, ComponentValue.S16, value => value.AsS16()),
        new PrimitiveElementType<ushort>(ComponentValueKind.U16, ComponentValue.U16, value => value.AsU16()),
        new PrimitiveElementType<int>(ComponentValueKind.S32, ComponentValue.S32, value => value.AsS32()),
        new PrimitiveElementType<uint>(ComponentValueKind.U32, ComponentValue.U32, value => value.AsU32()),
        new PrimitiveElementType<long>(ComponentValueKind.S64, ComponentValue.S64, value => value.AsS64()),
        new PrimitiveElementType<ulong>(ComponentValueKind.U64, ComponentValue.U64, value => value.AsU64()),
        new PrimitiveElementType<float>(ComponentValueKind.F32, ComponentValue.F32, value => value.AsF32()),
        new PrimitiveElementType<double>(ComponentValueKind.F64, ComponentValue.F64, value => value.AsF64()),
        new ListElementType<bool>(ComponentValue.Bool, value => value.AsBool()),
        new ListElementType<string>(ComponentValue.String, value => value.AsString()),
        new ListElementType<ComponentValue>(value => value, value => value),
#if NETCOREAPP3_0_OR_GREATER
        new ListElementType<System.Text.Rune>(ComponentValue.Char, value => value.AsRune()),
#endif
    };

    /// <summary>Gets the element type for <typeparamref name="T"/>.</summary>
    /// <exception cref="NotSupportedException">Thrown if there is none.</exception>
    public static ListElementType<T> Get<T>() =>
        Cache<T>.Type ?? throw new NotSupportedException(
            $"'{typeof(T)}' is not supported as the element type of a component list. " +
            $"Use a list of '{nameof(ComponentValue)}' instead.");

    /// <summary>
    /// Reads native list elements of a primitive type as an array, or returns null if they are
    /// not all of the same primitive type.
    /// </summary>
    public static IReadOnlyList<ComponentValue>? ReadPrimitives(IntPtr elements, int count)
    {
        foreach (var type in Types)
        {
            if (type.TryRead(elements, count) is { } values)
            {
                return values;
            }
        }

        return null;
    }

    protected virtual IReadOnlyList<ComponentValue>? TryRead(IntPtr elements, int count) => null;

    private static class Cache<T>
    {
        public static readonly ListElementType<T>? Type =
            (ListElementType<T>?)Array.Find(Types, type => type is ListElementType<T>);
    }
}

/// <summary>
/// An element type which is converted to and from one <see cref="ComponentValue"/> per element.
/// </summary>
internal class ListElementType<T> : ListElementType
{
    private readonly Func<ComponentValue, T> fromValue;

    public ListElementType(Func<T, ComponentValue> toValue, Func<ComponentValue, T> fromValue)
    {
        ToValue = toValue;
        this.fromValue = fromValue;
    }

    public Func<T, ComponentValue> ToValue { get; }

    /// <summary>Creates the elements of a list from an array, which is not copied.</summary>
    public virtual IReadOnlyList<ComponentValue> ToValues(T[] items) => Array.ConvertAll(items, item => ToValue(item));

    /// <summary>Gets the elements of a list as an array, which must not be changed.</summary>
    public virtual T[] FromValues(IReadOnlyList<ComponentValue> values)
    {
        var items = new T[values.Count];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = fromValue(values[i]);
        }

        return items;
    }
}

/// <summary>
/// A number type, whose values are stored in a <c>wasmtime_component_val_t</c> as they are.
/// </summary>
internal sealed class PrimitiveElementType<T> : ListElementType<T>
    where T : unmanaged
{
    public PrimitiveElementType(
        ComponentValueKind kind,
        Func<T, ComponentValue> toValue,
        Func<ComponentValue, T> fromValue)
        : base(toValue, fromValue)
    {
        Kind = kind;
    }

    public ComponentValueKind Kind { get; }

    public override IReadOnlyList<ComponentValue> ToValues(T[] items) => new PrimitiveList<T>(this, items);

    public override T[] FromValues(IReadOnlyList<ComponentValue> values) =>
        values is PrimitiveList<T> list ? list.Items : base.FromValues(values);

    protected override unsafe IReadOnlyList<ComponentValue>? TryRead(IntPtr elements, int count)
    {
        // An empty list has no elements to tell its type by.
        var element = (byte*)elements;
        if (count == 0 || element[0] != (byte)Kind)
        {
            return null;
        }

        var items = new T[count];
        for (var i = 0; i < items.Length; i++)
        {
            if (element[0] != (byte)Kind)
            {
                return null;
            }

            items[i] = *(T*)(element + ComponentValueMarshaller.ValuePayloadOffset);
            element += ComponentValueMarshaller.ValueSize;
        }

        return new PrimitiveList<T>(this, items);
    }
}

/// <summary>
/// The elements of a list held as an array of numbers. A <see cref="ComponentValue"/> is only
/// created for an element when it is accessed.
/// </summary>
internal abstract class PrimitiveList : IReadOnlyList<ComponentValue>
{
    public abstract int Count { get; }

    public abstract ComponentValue this[int index] { get; }

    /// <summary>
    /// Writes the elements as consecutive <c>wasmtime_component_val_t</c> values. The C API has
    /// no more compact form for the elements of a list.
    /// </summary>
    public abstract void Write(IntPtr elements);

    public IEnumerator<ComponentValue> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return this[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <inheritdoc/>
internal sealed class PrimitiveList<T> : PrimitiveList
    where T : unmanaged
{
    private readonly PrimitiveElementType<T> type;

    public PrimitiveList(PrimitiveElementType<T> type, T[] items)
    {
        this.type = type;
        Items = items;
    }

    public T[] Items { get; }

    public override int Count => Items.Length;

    public override ComponentValue this[int index] => type.ToValue(Items[index]);

    public override unsafe void Write(IntPtr elements)
    {
        var element = (byte*)elements;
        foreach (var item in Items)
        {
            element[0] = (byte)type.Kind;
            *(T*)(element + ComponentValueMarshaller.ValuePayloadOffset) = item;
            element += ComponentValueMarshaller.ValueSize;
        }
    }
}
