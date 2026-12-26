# Globals

The host creates a mutable integer. On each pass through a loop, the guest calls the host to print it and then doubles it.

## Share a global

The linker supplies a <xref:Wasmtime.Global> initialized to `1`. Both sides use the same global, so the host sees the new value as soon as the guest writes it.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/global
dotnet run
```

[View examples/global on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/global)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/global/Program.cs)]

</section>

<section id="wasm-source">

## global.wat

[!code-wasm[](../../examples/global/global.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/global/output.txt)]

</section>

</div>
