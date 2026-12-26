using System;
using System.IO;
using System.Text;
using Wasmtime;

using var engine = new Engine();
using var module = Module.FromTextFile(engine, "wasi.wat");
using var linker = new Linker(engine);
linker.DefineWasi();

Run("greet", "Ada");
Run("greet");

void Run(params string[] arguments)
{
    // The output can arrive in pieces, so decode it at the end.
    var output = new MemoryStream();
    using var store = new Store(engine);
    store.SetWasiConfiguration(new WasiConfiguration()
        .WithArgs(arguments)
        .WithStandardOutputCallback(bytes => output.Write(bytes)));

    var instance = linker.Instantiate(store, module);
    var exitCode = 0;
    try
    {
        instance.GetAction("_start")!();
    }
    catch (WasmtimeException ex) when (ex.ExitCode is not null)
    {
        exitCode = ex.ExitCode.Value;
    }

    Console.Write(Encoding.UTF8.GetString(output.ToArray()));
    Console.WriteLine($"Exit code {exitCode}");
}
