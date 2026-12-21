# Native AOT

An application that uses Wasmtime can be published with [native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/). Set `PublishAot` in the project file, then publish as usual.

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
</PropertyGroup>
```

```text
dotnet publish -c Release
```

The Wasmtime library is deployed next to the executable, as it is for any other application.

## Link Wasmtime into the executable

To get a single executable, also add the `BytecodeAlliance.Wasmtime.Static` package, in the same version as `Wasmtime`. It needs no other settings.

```text
dotnet add package BytecodeAlliance.Wasmtime.Static
```

## Register result types

Native AOT cannot generate code at run time. A tuple or a result type that is used as the result of a function has to be registered with <xref:Wasmtime.ReturnTypes> before its first use.

```csharp
ReturnTypes.RegisterTuple<int, long>();
ReturnTypes.RegisterFunctionResult<int>();

var pair = instance.GetFunction<(int, long)>("pair");
var divide = instance.GetFunction<int, int, FunctionResult<int>>("divide");
```

Register each type once, for example when the application starts. If a result type contains a tuple, register the tuple first. Your own result types are registered together with their builder.

```csharp
ReturnTypes.RegisterFunctionResult<MyResult, int, MyResultBuilder>();
ReturnTypes.RegisterActionResult<MyAction, MyActionBuilder>();
```

Using a type that is not registered throws a `NotSupportedException` that names it. Single values, <xref:Wasmtime.ActionResult> and `Function.Invoke` need no registration, and without native AOT nothing has to be registered.
