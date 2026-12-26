# Time and memory limits

A guest can loop forever or keep asking for more memory. You can limit both for each store.

## Limit the time

Turn on epoch interruption with <xref:Wasmtime.Config.WithEpochInterruption(System.Boolean)>. The engine then has a counter, the epoch, that goes up when you call <xref:Wasmtime.Engine.IncrementEpoch>. Each store has a deadline. Once the epoch gets there, the guest traps, and the call throws a [TrapException](errors.md) with the type `Interrupt`.

Increment the epoch at a fixed interval. One thread can do that for every store of the engine. Don't use a `Timer`, because its callbacks run on the thread pool. When guests keep the pool busy, they come too late.

Set the deadline with <xref:Wasmtime.Store.SetEpochDeadline(System.UInt64)> before each call to the guest. It counts from the current epoch. The example allows 10 steps of 100 ms, so the guest is stopped after about a second. Without a deadline, the guest is stopped right away.

Only the guest's own code is interrupted. If it's waiting for one of your callbacks, the call ends after the callback returns.

## Cancel a call

A deadline can also run a callback instead of stopping the guest. The callback returns the number of steps until the next deadline, or throws an exception to stop the guest. This is how you connect a `CancellationToken`.

```csharp
store.SetEpochDeadline(1);
store.SetEpochDeadlineCallback(_ =>
{
    cancellationToken.ThrowIfCancellationRequested();
    return 1;
});
```

The call then throws a `WasmtimeException` with the `OperationCanceledException` in `InnerException`.

## Limit the memory

<xref:Wasmtime.Store.SetLimits*> sets how large a memory can get. When the guest asks for more, `memory.grow` returns -1, and the guest has to deal with it. A module that starts with more memory than that can't be instantiated.

The size applies to each memory, so the example also limits the number of memories. Set the limits before you instantiate the module.

## Other limits

[Fuel](fuel.md) counts instructions instead of time. The same call always stops at the same place, but fuel slows the guest down more than a deadline does.

The guest can use 512 KiB of stack, so endless recursion traps with the type `StackOverflow`. You can change this with <xref:Wasmtime.Config.WithMaximumStackSize(System.Int32)>. The thread that calls the guest needs a larger stack than that, or the process ends instead.

None of this limits compiling a module, or what your callbacks do.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/limits
dotnet run
```

[View examples/limits on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/limits)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/limits/Program.cs)]

</section>

<section id="wasm-source">

## limits.wat

[!code-wasm[](../../examples/limits/limits.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/limits/output.txt)]

</section>

</div>
