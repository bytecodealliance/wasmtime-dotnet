using System;
using System.Diagnostics.CodeAnalysis;

namespace Wasmtime
{
    /// <summary>
    /// Registers function result types ahead of time.
    /// </summary>
    /// <remarks>
    /// Tuples and result types are normally set up with code generated at run time. Where that is not available
    /// (for example with native AOT), each such type must be registered once before a function uses it.
    /// Registration is optional everywhere else.
    /// </remarks>
    public static class ReturnTypes
    {
        /// <summary>
        /// Registers a tuple of two values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB>()
        {
            Registered<(TA, TB)>.Factory = new TupleFactory2<TA, TB>();
            Registered<(TA, TB)>.Converter = Tuple2ValueRawConverter<TA, TB>.Instance;
        }

        /// <summary>
        /// Registers a tuple of three values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB, TC>()
        {
            Registered<(TA, TB, TC)>.Factory = new TupleFactory3<TA, TB, TC>();
            Registered<(TA, TB, TC)>.Converter = Tuple3ValueRawConverter<TA, TB, TC>.Instance;
        }

        /// <summary>
        /// Registers a tuple of four values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB, TC, TD>()
        {
            Registered<(TA, TB, TC, TD)>.Factory = new TupleFactory4<TA, TB, TC, TD>();
            Registered<(TA, TB, TC, TD)>.Converter = Tuple4ValueRawConverter<TA, TB, TC, TD>.Instance;
        }

        /// <summary>
        /// Registers a tuple of five values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB, TC, TD, TE>()
        {
            Registered<(TA, TB, TC, TD, TE)>.Factory = new TupleFactory5<TA, TB, TC, TD, TE>();
        }

        /// <summary>
        /// Registers a tuple of six values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB, TC, TD, TE, TF>()
        {
            Registered<(TA, TB, TC, TD, TE, TF)>.Factory = new TupleFactory6<TA, TB, TC, TD, TE, TF>();
        }

        /// <summary>
        /// Registers a tuple of seven values as a function result.
        /// </summary>
        public static void RegisterTuple<TA, TB, TC, TD, TE, TF, TG>()
        {
            Registered<(TA, TB, TC, TD, TE, TF, TG)>.Factory = new TupleFactory7<TA, TB, TC, TD, TE, TF, TG>();
        }

        /// <summary>
        /// Registers a result type for functions without a return value.
        /// </summary>
        /// <typeparam name="TResult">The result type</typeparam>
        /// <typeparam name="TBuilder">Type of the builder used to construct TResult</typeparam>
        public static void RegisterActionResult<TResult, TBuilder>()
            where TResult : struct, IActionResult<TResult, TBuilder>
            where TBuilder : struct, IActionResultBuilder<TResult>
        {
            Registered<TResult>.Factory = new ActionResultFactory<TResult, TBuilder>();
        }

        /// <summary>
        /// Registers <see cref="FunctionResult{T}"/> for the given type of return value.
        /// If the return value is a tuple, register the tuple first.
        /// </summary>
        /// <typeparam name="TOk">Type contained in the result in the success case</typeparam>
        public static void RegisterFunctionResult<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TOk>()
        {
            RegisterFunctionResult<FunctionResult<TOk>, TOk, FunctionResultBuilder<TOk>>();
        }

        /// <summary>
        /// Registers a result type for functions with a return value.
        /// If the return value is a tuple, register the tuple first.
        /// </summary>
        /// <typeparam name="TResult">The result type</typeparam>
        /// <typeparam name="TOk">Type contained in the result in the success case</typeparam>
        /// <typeparam name="TBuilder">Type of the builder used to construct TResult</typeparam>
        public static void RegisterFunctionResult<TResult, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TOk, TBuilder>()
            where TResult : struct, IFunctionResult<TResult, TOk, TBuilder>
            where TBuilder : struct, IFunctionResultBuilder<TResult, TOk>
        {
            Registered<TResult>.Factory = new FunctionResultFactory<TResult, TOk, TBuilder>();
        }

        internal static NotSupportedException NotRegistered(Type type)
        {
            return new NotSupportedException($"The type '{type}' must be registered with '{nameof(ReturnTypes)}' before it is used as a function result, because code cannot be generated at run time here (for example with native AOT).");
        }

        internal static class Registered<T>
        {
            public static IReturnTypeFactory<T>? Factory;

            public static IValueRawConverter<T>? Converter;
        }
    }
}
