# How it fits together

A module holds compiled code. An instance connects that code to the memory, functions and other state it uses when it runs.

## From engine to instance

- An <xref:Wasmtime.Engine> compiles and runs WebAssembly. It is created from a <xref:Wasmtime.Config>, and one engine per process is usually enough.
- A <xref:Wasmtime.Module> is compiled WebAssembly code. Compiling is the expensive step, so keep the module and instantiate it as often as you need. A compiled module can also be saved with `Serialize` and loaded again with `Deserialize`.
- A <xref:Wasmtime.Store> owns everything that exists while code runs: instances, memories, globals, tables and host functions. Disposing the store frees them. Limits on [time, memory](limits.md) and [fuel](fuel.md) are set per store.
- A <xref:Wasmtime.Linker> is where the host defines what a module imports.
- An <xref:Wasmtime.Instance> is a module instantiated in a store. Its exports are how the host calls into the guest.

The module, linker and store used together must come from the same engine.

## Threads

An engine and its modules can be shared between threads. A store can be moved to another thread, but it and everything that belongs to it must only be used by one thread at a time.

So a host that handles many requests can share one engine and one compiled module, and create a new store and instance for each request.

## Versions

A package has the same version number as the Wasmtime release it contains. A new major version of Wasmtime can change the API, and so can a new major version of this package.

The NuGet link in the navigation shows which version the published site documents.

## Reading more

Most options on <xref:Wasmtime.Config> correspond to options in Wasmtime's [Rust API](https://docs.wasmtime.dev/api/wasmtime/struct.Config.html), whose documentation describes them in more detail. For background on Wasmtime itself, see the [Wasmtime book](https://docs.wasmtime.dev/).
