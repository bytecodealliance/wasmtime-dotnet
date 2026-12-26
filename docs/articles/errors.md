# Errors and traps

A guest that does something invalid, like dividing by zero, stops with a trap. A call into the guest can also fail because one of your callbacks threw an exception. You can tell the two apart by the exception you get.

## Catch the right exception

- A trap throws a <xref:Wasmtime.TrapException>. Its `Type` tells you the reason.
- An exception from your callback becomes a <xref:Wasmtime.WasmtimeException>, with your exception in `InnerException`.
- An invalid module or a missing import throws a <xref:Wasmtime.WasmtimeException> when you load or instantiate the module.
- A [WASI program](wasi.md) that calls `exit` throws a <xref:Wasmtime.WasmtimeException> with the code in `ExitCode`.

`TrapException` derives from `WasmtimeException`, so catch it first. Its `Frames` list the guest functions that were running, innermost first.

A missing export doesn't throw. `GetFunction` and `GetAction` return `null` if the module has no export with that name, or if its type isn't the one you asked for. An `i32` is an `int` and an `i64` is a `long`, so asking for a `uint` gives you `null` too.

If you expect traps, use [FunctionResult](xref:Wasmtime.FunctionResult`1) or <xref:Wasmtime.ActionResult> as the return type. The call then returns the trap instead of throwing it. An exception from your callback is still thrown.

## Use a new instance after a trap

After a trap, create a new store and instance. The guest stopped in the middle of something, so you can't know what state its memory and globals are in. The same goes for an exception from your callback.

You can still call the old instance, but you probably shouldn't, unless the guest is very simple, like the one in the example.

[Components](components.md) are different. A trap in a component is thrown as a plain `WasmtimeException`. After a trap or an exception from your callback, nothing in that store can be called any more, so you do need a new store.

## Traps on Windows

On Windows x64, an application that targets .NET 9 or later runs with hardware stack protection (Intel CET) if the processor supports it. Wasmtime can't handle a trap there. The process ends with exit code `0xC0000409` and nothing is thrown. To avoid that, turn the protection off in the project file, as the example does.

```xml
<PropertyGroup>
  <CETCompat>false</CETCompat>
</PropertyGroup>
```

If you need the protection, call [WithSignalsBasedTraps(false)](xref:Wasmtime.Config.WithSignalsBasedTraps(System.Boolean)) on the <xref:Wasmtime.Config> instead. The guest's code then checks for traps itself. It can take up to twice as long, and it has no Spectre mitigations.

None of this affects a guest that runs out of [fuel](fuel.md) or [time](limits.md), or an application that you start with `dotnet app.dll`.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/errors
dotnet run
```

[View examples/errors on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/errors)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/errors/Program.cs)]

</section>

<section id="wasm-source">

## errors.wat

[!code-wasm[](../../examples/errors/errors.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/errors/output.txt)]

</section>

</div>
