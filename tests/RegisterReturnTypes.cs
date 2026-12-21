using System.Runtime.CompilerServices;

namespace Wasmtime.Tests
{
    internal static class RegisterReturnTypes
    {
        [ModuleInitializer]
        internal static void Register()
        {
            // Register only where it is required, so that a normal test run keeps covering the types that are set up at run time
            if (RuntimeFeature.IsDynamicCodeSupported)
            {
                return;
            }

            ReturnTypes.RegisterTuple<int, int>();
            ReturnTypes.RegisterTuple<int, int, int>();
            ReturnTypes.RegisterTuple<long, double, object>();
            ReturnTypes.RegisterTuple<int, int, int, float>();
            ReturnTypes.RegisterTuple<int, int, int, float, double>();
            ReturnTypes.RegisterTuple<int, int, int, float, double, int>();
            ReturnTypes.RegisterTuple<int, int, int, float, double, int, int>();
            ReturnTypes.RegisterFunctionResult<int>();
            ReturnTypes.RegisterFunctionResult<float>();
            ReturnTypes.RegisterFunctionResult<double>();
            ReturnTypes.RegisterFunctionResult<MyCustomResult<int>, int, MyCustomResult<int>.MyCustomResultBuilder>();
        }
    }
}
