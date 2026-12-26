# Components

A component can take and return strings directly. Compare this with [Linear memory](memory.md), where the host reads the bytes itself.

## Link the component

The types in <xref:Wasmtime.Components> load and call WebAssembly components.

This component imports a `name` function from the host and exports a `greet` function. The host defines `name` in a <xref:Wasmtime.Components.ComponentLinker>, instantiates the component and calls `greet`. Arguments and results are passed as <xref:Wasmtime.Components.ComponentValue>.

## Pass a list

Create a list from .NET values with <xref:Wasmtime.Components.ComponentValue.ValueList*>, and read one with <xref:Wasmtime.Components.ComponentValue.AsValueList*>. This is also how you pass binary data, because a component takes bytes as a `list<u8>`.

```csharp
var resize = instance.GetFunction("resize")!;

byte[] image = File.ReadAllBytes("photo.jpg");
var result = resize.Call(ComponentValue.ValueList(image))!;
ReadOnlyMemory<byte> resized = result.AsValueList<byte>();
```

The .NET type has to match the type in the component, such as `byte` for `u8`, `int` for `s32` and `double` for `f64`. If the elements are records, create a `ComponentValue` for each one and use `List` and `AsList` instead.

Wasmtime converts every element on its own, so passing megabytes of data this way is slow.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/component
dotnet run
```

[View examples/component on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/component)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/component/Program.cs)]

</section>

<section id="wasm-source">

## greeter.wat

[!code-wasm[](../../examples/component/greeter.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/component/output.txt)]

</section>

</div>
