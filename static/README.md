This package contains the Wasmtime static libraries for the [.NET embedding of Wasmtime](https://www.nuget.org/packages/Wasmtime).

Reference it, in the same version as the `Wasmtime` package, to link Wasmtime into an application that is published with [native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/):

```text
$ dotnet add package BytecodeAlliance.Wasmtime.Static
```

Without it the Wasmtime shared library is deployed next to the executable, as it is for any other application.

The package only has an effect when `PublishAot` is set to `true`.
