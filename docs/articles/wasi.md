# WASI

A program compiled for WASI gets its arguments, files and output from the host. Wasmtime provides the functions that the program imports, and you decide what it can use.

This page is about modules that import `wasi_snapshot_preview1`. Compilers often call this target `wasip1`.

## Run a program

Add the WASI functions with <xref:Wasmtime.Linker.DefineWasi> and give the store a configuration with <xref:Wasmtime.Store.SetWasiConfiguration*>. Don't leave out the configuration, even if it's empty. Without one, the first WASI call ends your process.

Then call the export `_start`, which runs the program. The example uses the text format. To load a compiled program, use `Module.FromFile(engine, "program.wasm")`.

If the program calls `exit`, `_start` throws a <xref:Wasmtime.WasmtimeException> with the code in `ExitCode`, even if the code is 0. Wasmtime only accepts codes up to 125. With a higher one, `ExitCode` is `null`.

A library has no `_start`. If it exports `_initialize`, call that once before you call anything else.

## Choose what it can use

With an empty configuration, the program has no arguments, environment variables or files, and its output is thrown away. Add what it needs.

```csharp
store.SetWasiConfiguration(new WasiConfiguration()
    .WithArgs("convert", "/data/input.txt")
    .WithEnvironmentVariable("LANG", "en_US")
    .WithPreopenedDirectory("jobs/42", "/data", mutable: false)
    .WithInheritedStandardOutput());
```

The first argument is the name of the program. The program sees the directory `jobs/42` as `/data` and can't open anything outside of it. It can only read there, unless `mutable` is `true`.

To get the output as bytes, pass a callback like the example does. The callback runs on another thread while your call waits for it, so don't use the store in it. When the call returns, you have all the output.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/wasi
dotnet run
```

[View examples/wasi on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/wasi)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/wasi/Program.cs)]

</section>

<section id="wasm-source">

## wasi.wat

[!code-wasm[](../../examples/wasi/wasi.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/wasi/output.txt)]

</section>

</div>
