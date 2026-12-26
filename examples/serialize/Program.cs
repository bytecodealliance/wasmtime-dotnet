using System;
using System.IO;
using Wasmtime;

using var engine = new Engine();

// After a patch update, Wasmtime would still load the old file. With the
// version in the name, the update needs a new one.
var version = typeof(Module).Assembly.GetName().Version;
var path = Path.Combine(AppContext.BaseDirectory, $"gcd-{version}.cwasm");

// Do this once: compile the module and save the result.
using (var compiled = Module.FromTextFile(engine, "serialize.wat"))
{
    File.WriteAllBytes(path, compiled.Serialize());
}

// Do this every time the application starts: load it, without compiling.
using var module = Module.DeserializeFile(engine, "gcd", path);
using var store = new Store(engine);

var instance = new Instance(store, module);
var gcd = instance.GetFunction<int, int, int>("gcd")!;
Console.WriteLine($"gcd(27, 6) = {gcd(27, 6)}");
