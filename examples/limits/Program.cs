using System;
using System.Threading;
using Wasmtime;

using var engine = new Engine(new Config().WithEpochInterruption(true));
using var module = Module.FromTextFile(engine, "limits.wat");
using var store = new Store(engine);

// Advance the epoch every 100 ms, on a thread that no guest can occupy.
using var stop = new ManualResetEvent(false);
var clock = new Thread(() =>
{
    while (!stop.WaitOne(100))
    {
        engine.IncrementEpoch();
    }
});
clock.Start();

// Allow one memory of up to 10 pages. A page is 64 KiB.
store.SetLimits(memorySize: 10 * Memory.PageSize, memories: 1);

store.SetEpochDeadline(10);
var instance = new Instance(store, module);
var grow = instance.GetFunction<int, int>("grow")!;
var spin = instance.GetAction("spin")!;

Console.WriteLine($"Adding 9 pages returns {grow(9)}");
Console.WriteLine($"Adding 1 more returns {grow(1)}");

try
{
    store.SetEpochDeadline(10);
    spin();
}
catch (TrapException ex) when (ex.Type == TrapCode.Interrupt)
{
    Console.WriteLine("The guest ran for too long and was stopped");
}

stop.Set();
clock.Join();
