using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Wasmtime.Components;
using Xunit;

namespace Wasmtime.Tests
{
    public class ComponentFunctionFixture : ComponentFixture { }

    public sealed class ComponentFunctionTests : IClassFixture<ComponentFunctionFixture>, IDisposable
    {
        private readonly ComponentFunctionFixture fixture;
        private readonly ComponentLinker linker;
        private readonly Store store;

        public ComponentFunctionTests(ComponentFunctionFixture fixture)
        {
            this.fixture = fixture;
            store = new Store(fixture.Engine);
            linker = new ComponentLinker(fixture.Engine);
        }

        public void Dispose()
        {
            store.Dispose();
            linker.Dispose();
        }

        private ComponentInstance InstantiateTinyComponent()
        {
            using var component = fixture.LoadComponent("tiny.wat");
            return linker.Instantiate(store, component);
        }

        [Fact]
        public void ItCallsAnExportedFunction()
        {
            var instance = InstantiateTinyComponent();

            var add = instance.GetFunction("add");

            add.Should().NotBeNull();
            add!.Call(ComponentValue.S32(2), ComponentValue.S32(3))!.AsS32().Should().Be(5);
        }

        [Fact]
        public void ItReportsTheFunctionSignature()
        {
            var instance = InstantiateTinyComponent();

            var add = instance.GetFunction("add")!;

            add.ParameterCount.Should().Be(2);
            add.HasResult.Should().BeTrue();
        }

        [Fact]
        public void ItCallsAFunctionRepeatedly()
        {
            var instance = InstantiateTinyComponent();
            var add = instance.GetFunction("add")!;

            for (var i = 0; i < 100; i++)
            {
                add.Call(ComponentValue.S32(i), ComponentValue.S32(i))!.AsS32().Should().Be(i * 2);
            }
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(-1, 1, 0)]
        [InlineData(int.MaxValue, 1, int.MinValue)]
        [InlineData(int.MinValue, -1, int.MaxValue)]
        public void ItRoundTripsArgumentsAndResults(int a, int b, int expected)
        {
            var instance = InstantiateTinyComponent();
            var add = instance.GetFunction("add")!;

            add.Call(ComponentValue.S32(a), ComponentValue.S32(b))!.AsS32().Should().Be(expected);
        }

        [Fact]
        public void ItReturnsNullForAnUnknownExport()
        {
            var instance = InstantiateTinyComponent();

            instance.GetExport("nope").Should().BeNull();
            instance.GetFunction("nope").Should().BeNull();
            instance.GetFunction("no:such/iface", "nope").Should().BeNull();
        }

        [Fact]
        public void ItThrowsForTheWrongNumberOfArguments()
        {
            var instance = InstantiateTinyComponent();
            var add = instance.GetFunction("add")!;

            add.Invoking(f => f.Call(ComponentValue.S32(1)))
                .Should().Throw<ArgumentException>().WithMessage("*2 argument(s)*1 were given*");
            add.Invoking(f => f.Call())
                .Should().Throw<ArgumentException>();
        }

        [Fact]
        public void ItThrowsForNullArguments()
        {
            var instance = InstantiateTinyComponent();
            var add = instance.GetFunction("add")!;

            add.Invoking(f => f.Call((ComponentValue[])null!)).Should().Throw<ArgumentNullException>();
            instance.Invoking(i => i.GetExport(null!)).Should().Throw<ArgumentNullException>();
            instance.Invoking(i => i.GetFunction((ComponentExport)null!)).Should().Throw<ArgumentNullException>();
            instance.Invoking(i => i.GetFunction("no:such/iface", null!)).Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void ItUsesOneArgumentCountForMarshalling()
        {
            var instance = InstantiateTinyComponent();
            var add = instance.GetFunction("add")!;
            var arguments = new ChangingCountList(ComponentValue.S32(2), ComponentValue.S32(3));

            add.Call(arguments)!.AsS32().Should().Be(5);
        }

        [Fact]
        public void ItCallsBackIntoTheHost()
        {
            var observed = 0;

            using (var root = linker.Root())
            using (var host = root.AddInstance("host"))
            {
                host.DefineFunction("transform", (arguments, results) =>
                {
                    observed = arguments[0].AsS32();
                    results[0] = ComponentValue.S32(observed * 2);
                });

                host.DefineFunction("greet", (arguments, results) =>
                    results[0] = ComponentValue.String($"hello, {arguments[0].AsString()}"));
            }

            using var component = fixture.LoadComponent("host-import.wat");
            var instance = linker.Instantiate(store, component);

            instance.GetFunction("run")!.Call(ComponentValue.S32(21))!.AsS32().Should().Be(42);
            observed.Should().Be(21);
        }

        [Fact]
        public void ItSurfacesHostExceptionsAsTraps()
        {
            using (var root = linker.Root())
            using (var host = root.AddInstance("host"))
            {
                host.DefineFunction("transform", (arguments, results) =>
                    throw new InvalidOperationException("host went bang"));
                host.DefineFunction("greet", (arguments, results) =>
                    results[0] = ComponentValue.String(string.Empty));
            }

            using var component = fixture.LoadComponent("host-import.wat");
            linker.Invoking(l => l.Instantiate(store, component))
                .Should().Throw<WasmtimeException>()
                .WithMessage("*host went bang*");
        }

        [Fact]
        public void ItThrowsWhenAHostFunctionDoesNotSetItsResult()
        {
            using (var root = linker.Root())
            using (var host = root.AddInstance("host"))
            {
                host.DefineFunction("transform", (arguments, results) => { });
                host.DefineFunction("greet", (arguments, results) =>
                    results[0] = ComponentValue.String(string.Empty));
            }

            using var component = fixture.LoadComponent("host-import.wat");
            linker.Invoking(l => l.Instantiate(store, component))
                .Should().Throw<WasmtimeException>()
                .WithMessage("*did not assign result*");
        }

        /// <summary>
        /// A trap poisons its entire Store, not just the instance that trapped. This holds for
        /// guest-side traps and for host callbacks that throw, so it is pinned here: sharing a
        /// Store across calls that may trap silently breaks every later call.
        /// </summary>
        [Fact]
        public void ATrapPoisonsTheWholeStore()
        {
            using var tiny = fixture.LoadComponent("tiny.wat");
            using var trap = fixture.LoadComponent("trap.wat");

            var add = linker.Instantiate(store, tiny).GetFunction("add")!;
            add.Call(ComponentValue.S32(1), ComponentValue.S32(1))!.AsS32().Should().Be(2);

            linker.Instantiate(store, trap).GetFunction("boom")!
                .Invoking(f => f.Call())
                .Should().Throw<WasmtimeException>();

            add.Invoking(f => f.Call(ComponentValue.S32(1), ComponentValue.S32(1)))
                .Should().Throw<WasmtimeException>()
                .WithMessage("*cannot enter component instance*");
        }
        private sealed class ChangingCountList : IReadOnlyList<ComponentValue>
        {
            private readonly ComponentValue[] items;
            private int countReads;

            public ChangingCountList(params ComponentValue[] items)
            {
                this.items = items;
            }

            public int Count => countReads++ == 0 ? items.Length : items.Length + 1;

            public ComponentValue this[int index] => items[index];

            public IEnumerator<ComponentValue> GetEnumerator() => ((IEnumerable<ComponentValue>)items).GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
            }

        private ComponentInstance InstantiateStrings(ComponentLinker linker, Store store)
        {
            using var component = fixture.Strings();
            return linker.Instantiate(store, component);
        }

        [Theory]
        [InlineData("world", "hi world")]
        [InlineData("", "hi ")]
        [InlineData("h\u00e9llo", "hi h\u00e9llo")]
        [InlineData("\u4e16\u754c", "hi \u4e16\u754c")]
        [InlineData("\ud83c\udf89", "hi \ud83c\udf89")]
        public void ItPassesAndReturnsStrings(string name, string expected)
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var greet = InstantiateStrings(linker, store).GetFunction("greet")!;

            greet.Call(ComponentValue.String(name))!.AsString().Should().Be(expected);
        }

        /// <summary>
        /// The guest reports the byte length it was given, so this fails if the argument was
        /// encoded as anything other than UTF-8.
        /// </summary>
        [Theory]
        [InlineData("abc", 3)]
        [InlineData("h\u00e9llo", 6)]
        [InlineData("\u4e16\u754c", 6)]
        [InlineData("\ud83c\udf89", 4)]
        [InlineData("", 0)]
        public void ItPassesStringsAsUtf8(string name, int expectedByteLength)
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var length = InstantiateStrings(linker, store).GetFunction("length")!;

            length.Call(ComponentValue.String(name))!.AsS32().Should().Be(expectedByteLength);
        }

        [Fact]
        public void ItReturnsALongStringFromTheGuest()
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var greet = InstantiateStrings(linker, store).GetFunction("greet")!;

            var name = new string('x', 10_000);

            greet.Call(ComponentValue.String(name))!.AsString().Should().Be("hi " + name);
        }

        [Fact]
        public void ItReturnsAListFromTheGuest()
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var numbers = InstantiateStrings(linker, store).GetFunction("numbers")!;

            numbers.ParameterCount.Should().Be(0);

            var result = numbers.Call()!.AsList();

            result.Should().HaveCount(3);
            result[0].AsS32().Should().Be(10);
            result[1].AsS32().Should().Be(20);
            result[2].AsS32().Should().Be(30);
        }

        private ComponentInstance InstantiateBytes(ComponentLinker linker, Store store)
        {
            using (var root = linker.Root())
            using (var host = root.AddInstance("host"))
            {
                host.DefineFunction("reverse", (arguments, results) =>
                {
                    var bytes = arguments[0].AsValueList<byte>().ToArray();
                    Array.Reverse(bytes);
                    results[0] = ComponentValue.ValueList(bytes);
                });
            }

            using var component = fixture.LoadComponent("bytes.wat");
            return linker.Instantiate(store, component);
        }

        private static byte[] Bytes(int length)
        {
            var bytes = new byte[length];
            new Random(length).NextBytes(bytes);
            return bytes;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(100_000)]
        public void ItPassesAndReturnsValueLists(int length)
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var echo = InstantiateBytes(linker, store).GetFunction("echo")!;
            var bytes = Bytes(length);

            echo.Call(ComponentValue.ValueList(bytes))!.AsValueList<byte>().ToArray().Should().Equal(bytes);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(100_000)]
        public void ItPassesValueListsToAndFromHostFunctions(int length)
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var reverse = InstantiateBytes(linker, store).GetFunction("reverse")!;
            var bytes = Bytes(length);

            reverse.Call(ComponentValue.ValueList(bytes))!.AsValueList<byte>().ToArray()
                .Should().Equal(bytes.Reverse());
        }

        /// <summary>
        /// The guest cannot tell how a list was created, and a list it returns can still be read one
        /// element at a time.
        /// </summary>
        [Fact]
        public void ItTreatsValueListsAndListsOfValuesAlike()
        {
            using var store = fixture.CreateStore();
            using var linker = new ComponentLinker(fixture.Engine);
            var echo = InstantiateBytes(linker, store).GetFunction("echo")!;
            var items = ComponentValue.List(new[] { ComponentValue.U8(1), ComponentValue.U8(2) });

            echo.Call(items)!.AsValueList<byte>().ToArray().Should().Equal(1, 2);
            echo.Call(ComponentValue.ValueList<byte>([1, 2]))!.AsList()
                .Select(item => item.AsU8()).Should().Equal(1, 2);
        }
    }
}
