# Linear memory

To send a string to C#, the guest passes its address in linear memory and its length in bytes.

## Read the bytes

In [memory.wat](#wasm-source), the guest's memory starts with `Hello World` at offset zero, and the guest calls `log` with the values `0` and `11`.

The <xref:Wasmtime.Caller> gives the host access to the exported <xref:Wasmtime.Memory> named `mem`. [Memory.ReadString](xref:Wasmtime.Memory.ReadString(System.Int64,System.Int32,System.Text.Encoding)) decodes those 11 bytes as UTF-8.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/memory
dotnet run
```

[View examples/memory on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/memory)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/memory/Program.cs)]

</section>

<section id="wasm-source">

## memory.wat

[!code-wasm[](../../examples/memory/memory.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/memory/output.txt)]

</section>

</div>
