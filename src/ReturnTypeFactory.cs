using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Wasmtime
{
    interface IReturnTypeFactory<out TReturn>
    {
        TReturn? Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values);
    }

    internal static class ReturnTypeFactory<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TReturn>
    {
        [UnconditionalSuppressMessage("Trimming", "IL2055",
            Justification = "The factories only create the builders with `default` and only look at the interfaces of a value type that is itself a result type.")]
        public static IReturnTypeFactory<TReturn> Create()
        {
            // First, check if the type was registered ahead of time
            var registered = ReturnTypes.Registered<TReturn>.Factory;
            if (registered != null)
            {
                return registered;
            }

            // The builder of `ActionResult` is known, so it does not have to be registered
            if (typeof(TReturn) == typeof(ActionResult))
            {
                return (IReturnTypeFactory<TReturn>)(object)new ActionResultFactory<ActionResult, ActionResultBuilder>();
            }

            var resultInterface = typeof(TReturn).TryGetResultInterface();
            if (resultInterface == null && !typeof(TReturn).IsTupleType())
            {
                return new NonTupleTypeFactory<TReturn>();
            }

#if NET5_0_OR_GREATER
            if (!RuntimeFeature.IsDynamicCodeSupported)
            {
                throw ReturnTypes.NotRegistered(typeof(TReturn));
            }
#endif

            // Check if the value is a result builder
            if (resultInterface != null)
            {
                if (resultInterface.GetGenericTypeDefinition() == typeof(IActionResult<,>))
                {
                    var genericArgs = resultInterface.GetGenericArguments();
                    var builderType = genericArgs[1];
                    var returnType = genericArgs[0];

                    return (IReturnTypeFactory<TReturn>)Activator.CreateInstance(typeof(ActionResultFactory<,>).MakeGenericType(returnType, builderType))!;
                }

                if (resultInterface.GetGenericTypeDefinition() == typeof(IFunctionResult<,,>))
                {
                    var genericArgs = resultInterface.GetGenericArguments();
                    var resultType = genericArgs[0];
                    var valueType = genericArgs[1];
                    var builderType = genericArgs[2];

                    return (IReturnTypeFactory<TReturn>)Activator.CreateInstance(typeof(FunctionResultFactory<,,>).MakeGenericType(resultType, valueType, builderType))!;
                }

                // If this happens checks that this method and `TryGetResultInterface` both handle the same set of interfaces!
                throw new InvalidOperationException("Unknown Result type");
            }

            var types = typeof(TReturn).GetGenericArguments();
            return (IReturnTypeFactory<TReturn>)Activator.CreateInstance(GetTupleFactoryType(types.Length).MakeGenericType(types))!;
        }

        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
        private static Type GetTupleFactoryType(int arity)
        {
            return arity switch
            {
                2 => typeof(TupleFactory2<,>),
                3 => typeof(TupleFactory3<,,>),
                4 => typeof(TupleFactory4<,,,>),
                5 => typeof(TupleFactory5<,,,,>),
                6 => typeof(TupleFactory6<,,,,,>),
                7 => typeof(TupleFactory7<,,,,,,>),
                _ => throw new InvalidOperationException("Too many return types in tuple"),
            };
        }
    }

    internal class ActionResultFactory<TResult, TBuilder>
        : IReturnTypeFactory<TResult>
        where TBuilder : struct, IActionResultBuilder<TResult>
        where TResult : struct, IActionResult<TResult, TBuilder>
    {
        public TResult Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap == IntPtr.Zero)
            {
                return default(TBuilder).Create();
            }
            else
            {
                using var accessor = new TrapAccessor(trap);
                return default(TBuilder).Create(accessor);
            }
        }
    }

    internal class FunctionResultFactory<TResult, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TValue, TBuilder>
        : IReturnTypeFactory<TResult>
        where TBuilder : struct, IFunctionResultBuilder<TResult, TValue>
        where TResult : struct
    {
        private readonly IReturnTypeFactory<TValue> _valueFactory = ReturnTypeFactory<TValue>.Create();

        public TResult Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap == IntPtr.Zero)
            {
                var result = _valueFactory.Create(storeContext, store, trap, values);
                return default(TBuilder).Create(result);
            }
            else
            {
                using var accessor = new TrapAccessor(trap);
                return default(TBuilder).Create(accessor);
            }
        }
    }

    internal class NonTupleTypeFactory<TReturn>
        : IReturnTypeFactory<TReturn>
    {
        private readonly IValueRawConverter<TReturn> converter = ValueRaw.Converter<TReturn>();

        public TReturn? Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return converter.Unbox(storeContext, store, values[0]);
        }
    }

    internal class TupleFactory2<TA, TB>
        : IReturnTypeFactory<(TA, TB)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();

        public (TA, TB) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!
            );
        }
    }

    internal class TupleFactory3<TA, TB, TC>
        : IReturnTypeFactory<(TA, TB, TC)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();
        private readonly IValueRawConverter<TC> converterC = ValueRaw.Converter<TC>();

        public (TA, TB, TC) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!,
                converterC.Unbox(storeContext, store, values[2])!
            );
        }
    }

    internal class TupleFactory4<TA, TB, TC, TD>
        : IReturnTypeFactory<(TA, TB, TC, TD)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();
        private readonly IValueRawConverter<TC> converterC = ValueRaw.Converter<TC>();
        private readonly IValueRawConverter<TD> converterD = ValueRaw.Converter<TD>();

        public (TA, TB, TC, TD) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!,
                converterC.Unbox(storeContext, store, values[2])!,
                converterD.Unbox(storeContext, store, values[3])!
            );
        }
    }

    internal class TupleFactory5<TA, TB, TC, TD, TE>
        : IReturnTypeFactory<(TA, TB, TC, TD, TE)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();
        private readonly IValueRawConverter<TC> converterC = ValueRaw.Converter<TC>();
        private readonly IValueRawConverter<TD> converterD = ValueRaw.Converter<TD>();
        private readonly IValueRawConverter<TE> converterE = ValueRaw.Converter<TE>();

        public (TA, TB, TC, TD, TE) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!,
                converterC.Unbox(storeContext, store, values[2])!,
                converterD.Unbox(storeContext, store, values[3])!,
                converterE.Unbox(storeContext, store, values[4])!
            );
        }
    }

    internal class TupleFactory6<TA, TB, TC, TD, TE, TF>
        : IReturnTypeFactory<(TA, TB, TC, TD, TE, TF)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();
        private readonly IValueRawConverter<TC> converterC = ValueRaw.Converter<TC>();
        private readonly IValueRawConverter<TD> converterD = ValueRaw.Converter<TD>();
        private readonly IValueRawConverter<TE> converterE = ValueRaw.Converter<TE>();
        private readonly IValueRawConverter<TF> converterF = ValueRaw.Converter<TF>();

        public (TA, TB, TC, TD, TE, TF) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!,
                converterC.Unbox(storeContext, store, values[2])!,
                converterD.Unbox(storeContext, store, values[3])!,
                converterE.Unbox(storeContext, store, values[4])!,
                converterF.Unbox(storeContext, store, values[5])!
            );
        }
    }

    internal class TupleFactory7<TA, TB, TC, TD, TE, TF, TG>
        : IReturnTypeFactory<(TA, TB, TC, TD, TE, TF, TG)>
    {
        private readonly IValueRawConverter<TA> converterA = ValueRaw.Converter<TA>();
        private readonly IValueRawConverter<TB> converterB = ValueRaw.Converter<TB>();
        private readonly IValueRawConverter<TC> converterC = ValueRaw.Converter<TC>();
        private readonly IValueRawConverter<TD> converterD = ValueRaw.Converter<TD>();
        private readonly IValueRawConverter<TE> converterE = ValueRaw.Converter<TE>();
        private readonly IValueRawConverter<TF> converterF = ValueRaw.Converter<TF>();
        private readonly IValueRawConverter<TG> converterG = ValueRaw.Converter<TG>();

        public (TA, TB, TC, TD, TE, TF, TG) Create(StoreContext storeContext, Store store, IntPtr trap, Span<ValueRaw> values)
        {
            if (trap != IntPtr.Zero)
            {
                throw TrapException.FromOwnedTrap(trap);
            }

            return (
                converterA.Unbox(storeContext, store, values[0])!,
                converterB.Unbox(storeContext, store, values[1])!,
                converterC.Unbox(storeContext, store, values[2])!,
                converterD.Unbox(storeContext, store, values[3])!,
                converterE.Unbox(storeContext, store, values[4])!,
                converterF.Unbox(storeContext, store, values[5])!,
                converterG.Unbox(storeContext, store, values[6])!
            );
        }
    }
}
