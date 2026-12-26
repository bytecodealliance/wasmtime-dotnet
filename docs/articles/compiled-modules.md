# Saving compiled modules

Loading a compiled module is much faster than compiling it. You can compile a module once, save the result to a file and load that file every time the application starts.

## Save and load a module

<xref:Wasmtime.Module.Serialize> returns the compiled code as an array of bytes. <xref:Wasmtime.Module.DeserializeFile*> loads it from a file, and <xref:Wasmtime.Module.Deserialize*> loads it from memory. A <xref:Wasmtime.Components.Component> has the same methods.

## Know when to compile again

A file only loads with the same major version of Wasmtime, on the same operating system and type of processor, and in an engine with the same settings. In any other case you get a `WasmtimeException`. Keep the original module, so that you can compile it again.

Wasmtime doesn't notice a patch release. Code compiled by 51.0.1 still loads in 51.0.2, even if the update fixes a bug in the compiler. The example puts the version of the package in the file name, so an update never loads an old file.

## Only load files you made yourself

A compiled module is machine code, and Wasmtime doesn't check that code when it loads the file. Anyone who can change the file can run their own code in your process. If other people give you modules to run, ask for the `.wasm` file and compile it yourself.

`DeserializeFile` maps the file into memory, so don't change it while the module is in use. Windows keeps the file locked until you dispose the module and every store that uses it.

## Use the cache instead

Wasmtime can also do this on its own. With <xref:Wasmtime.Config.WithCacheConfig(System.String)>, it saves every module that it compiles, and loads it from the cache the next time you create a module from the same bytes. The cache does notice patch releases.

The cache starts empty again after each new build of your application, because it depends on the file time of the executable. If you start the application with `dotnet app.dll`, that executable is `dotnet` itself, so the cache stays.

Pass `null` for the default settings, or the path to a [configuration file](https://docs.wasmtime.dev/cli-cache.html).

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root. The first one also downloads Wasmtime.

```text
dotnet build src
cd examples/serialize
dotnet run
```

[View examples/serialize on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/serialize)

<div class="sample-files">

<section id="host-source">

## Program.cs

[!code-csharp[](../../examples/serialize/Program.cs)]

</section>

<section id="wasm-source">

## serialize.wat

[!code-wasm[](../../examples/serialize/serialize.wat)]

</section>

<section id="output">

## Expected output

[!code-text[](../../examples/serialize/output.txt)]

</section>

</div>
