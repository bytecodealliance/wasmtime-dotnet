using System;
using Wasmtime;

// Windows also needs the CETCompat setting in errors.csproj. Without it,
// the first trap ends the process.
using var engine = new Engine();
using var module = Module.FromTextFile(engine, "errors.wat");
using var linker = new Linker(engine);
using var store = new Store(engine);

linker.DefineFunction("host", "price", (int product) =>
    product == 1
        ? 25
        : throw new ArgumentException($"There is no product {product}."));

var instance = linker.Instantiate(store, module);
var total = instance.GetFunction<int, int, int>("total")!;
var divide = instance.GetFunction<int, int, int>("divide")!;

Print(() => total(1, 2));
Print(() => total(7, 2));
Print(() => divide(6, 0));
Print(() => divide(6, 3));

// A FunctionResult holds the trap, so nothing is thrown.
var tryDivide =
    instance.GetFunction<int, int, FunctionResult<int>>("divide")!;
var result = tryDivide(6, 0);
if (result.Type == ResultType.Trap)
{
    Console.WriteLine($"Returned a trap: {result.Trap.Type}");
}

static void Print(Func<int> call)
{
    try
    {
        Console.WriteLine(call());
    }
    catch (TrapException ex)
    {
        var function = ex.Frames![0].FunctionName;
        Console.WriteLine($"The guest trapped in {function}: {ex.Type}");
    }
    catch (WasmtimeException ex) when (ex.InnerException is not null)
    {
        Console.WriteLine($"The callback threw: {ex.InnerException.Message}");
    }
}
