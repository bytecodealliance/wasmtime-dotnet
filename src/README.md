## Installation

You can add a package reference with the [.NET SDK](https://dotnet.microsoft.com/):

```text
$ dotnet add package wasmtime
```

The [documentation](https://bytecodealliance.github.io/wasmtime-dotnet/) has walkthroughs and the API reference.

## Introduction

For this introduction, we'll be using a simple WebAssembly module that imports a `hello` function and exports a `run` function:

```wat
(module
  (func $hello (import "" "hello"))
  (func (export "run") (call $hello))
)
```

To use this module from .NET, create a new console project:

```
$ mkdir wasmintro
$ cd wasmintro
$ dotnet new console
```

Next, add a reference to the [Wasmtime package](https://www.nuget.org/packages/Wasmtime):

```
$ dotnet add package wasmtime
```

Replace the contents of `Program.cs` with the following code:

```csharp
using System;
using Wasmtime;

using var engine = new Engine();

using var module = Module.FromText(
    engine,
    "hello",
    "(module (func $hello (import \"\" \"hello\")) (func (export \"run\") (call $hello)))"
);

using var linker = new Linker(engine);
using var store = new Store(engine);

linker.Define(
    "",
    "hello",
    Function.FromCallback(store, () => Console.WriteLine("Hello from C#!"))
);

var instance = linker.Instantiate(store, module);
var run = instance.GetAction("run")!;
run();
```

An `Engine` is created and then a WebAssembly module is loaded from a string in WebAssembly text format.

A `Linker` defines a function called `hello` that simply prints a hello message.

The module is instantiated and the instance's `run` export is invoked.

To run the application, simply use `dotnet`:

```
$ dotnet run
```

This should print `Hello from C#!`.

## Native AOT

An application that uses Wasmtime can be published with [native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/). The Wasmtime library is then deployed next to the executable, as it is for any other application.

To link Wasmtime into the executable instead, also add the `BytecodeAlliance.Wasmtime.Static` package, in the same version as `Wasmtime`:

```text
$ dotnet add package BytecodeAlliance.Wasmtime.Static
```

A tuple, a `FunctionResult<T>` or a custom result type that is used as the result of a function has to be registered once before its first use, because native AOT cannot generate the code for it at run time:

```csharp
ReturnTypes.RegisterTuple<int, long>();
ReturnTypes.RegisterFunctionResult<int>();
```

Without the registration, using such a type throws a `NotSupportedException` that names it. Single values, `ActionResult` and `Function.Invoke` need no registration.

## Traps on Windows

On Windows x64, a trap ends the process if the application targets .NET 9 or later. To get a `TrapException` instead, set `CETCompat` to `false` in the project file or turn off signals-based traps with `Config.WithSignalsBasedTraps(false)`. See [#374](https://github.com/bytecodealliance/wasmtime-dotnet/issues/374).
