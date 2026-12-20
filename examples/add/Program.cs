using System;
using Wasmtime;

using var engine = new Engine();
using var store = new Store(engine);
using var module = Module.FromText(engine, "math", """
    (module
      (func (export "add") (param i32 i32) (result i32)
        local.get 0
        local.get 1
        i32.add))
    """);

var instance = new Instance(store, module);
var add = instance.GetFunction<int, int, int>("add")!;
Console.WriteLine(add(40, 2));
