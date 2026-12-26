# Store data

A store can hold an object that all its host functions can use. This example replaces that object during a call.

## Read and replace the data

Inside the callback, use <xref:Wasmtime.Caller> to get or replace the data. After the call, read the same object from the <xref:Wasmtime.Store>.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/storedata
dotnet run
```

[View examples/storedata on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/storedata)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/storedata/Program.cs)]

</section>

<section id="wasm-source">

## storedata.wat

[!code-wasm[](../../examples/storedata/storedata.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/storedata/output.txt)]

</section>

</div>
