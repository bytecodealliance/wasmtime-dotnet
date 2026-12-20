# Host functions

A WebAssembly [module](xref:Wasmtime.Module) can call a C# method by importing it. Here the module calls `hello` whenever the host invokes `run`.

## Create a console project

```text
mkdir hello
cd hello
dotnet new console
dotnet add package Wasmtime
```

## Add the module

Save [hello.wat](#wasm-source) beside `hello.csproj`. Add this item group inside the project's `<Project>` element so the build copies the module to the output directory.

```xml
<ItemGroup>
  <None Update="hello.wat"
        CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

## Define the callback

Replace [Program.cs](#host-source) with the host code. [Function.FromCallback](xref:Wasmtime.Function.FromCallback*) wraps the C# delegate. The [linker](xref:Wasmtime.Linker) registers it under the name the guest imports.

Then run the program.

```text
dotnet run
```

For the roles of the <xref:Wasmtime.Engine>, <xref:Wasmtime.Store> and <xref:Wasmtime.Instance>, see [How it fits together](concepts.md).

[View examples/hello on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/hello)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/hello/Program.cs)]

</section>

<section id="wasm-source">

## hello.wat

[!code-wasm[](../../examples/hello/hello.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/hello/output.txt)]

</section>

</div>
