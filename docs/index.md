# Wasmtime for .NET

Run WebAssembly modules and components from C#. The [NuGet package](https://www.nuget.org/packages/Wasmtime) includes the native Wasmtime runtime.

## Installation

Run this command in your .NET console project.

```text
dotnet add package Wasmtime
```

## Call a Wasm function

Replace `Program.cs` with the code below. It defines a Wasm module in a C# raw string, then calls the module's `add` function.

<div class="filename">Program.cs</div>

[!code-csharp[](../examples/add/Program.cs)]

Run the program with `dotnet run`. You should see the sum of 40 and 2.

[!code-text[](../examples/add/output.txt)]

<div class="used">

## Types and methods

- [Engine](xref:Wasmtime.Engine)
- [Store](xref:Wasmtime.Store)
- [Module.FromText](xref:Wasmtime.Module.FromText(Wasmtime.Engine,System.String,System.String))
- [Instance](xref:Wasmtime.Instance)
- [Instance.GetFunction](xref:Wasmtime.Instance.GetFunction``3(System.String))

</div>

The first two type arguments to [GetFunction](xref:Wasmtime.Instance.GetFunction``3(System.String)) describe the inputs. The last one describes the return value.

## Call back into C\#

A module can also import a function from its host. [Define a C# callback](articles/host-functions.md) and call it from WebAssembly, or see how to [read a string from guest memory](articles/memory.md).
