# Fuel limits

A store can limit how much work a guest does. When the guest runs out of fuel, execution traps. To limit time or memory instead, see [Time and memory limits](limits.md).

## Charge for host calls

Turn it on with <xref:Wasmtime.Config.WithFuelConsumption(System.Boolean)> and give the store some fuel through <xref:Wasmtime.Store.Fuel>. A host function can also charge for its own work through <xref:Wasmtime.Caller.Fuel>.

Here the host function takes 1000 units of fuel on each call. When less than that is left, its `checked` subtraction throws, and the call fails with a <xref:Wasmtime.WasmtimeException>.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/consumefuel
dotnet run
```

[View examples/consumefuel on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/consumefuel)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/consumefuel/Program.cs)]

</section>

<section id="wasm-source">

## consumefuel.wat

[!code-wasm[](../../examples/consumefuel/consumefuel.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/consumefuel/output.txt)]

</section>

</div>
