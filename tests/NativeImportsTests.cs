using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using FluentAssertions;
using Xunit;

namespace Wasmtime.Tests
{
    public sealed class NativeImportsTests
    {
        [Fact]
        public void ItFindsEveryImportInTheNativeLibrary()
        {
            var assembly = typeof(Engine).Assembly;
            var library = NativeLibrary.Load(Engine.LibraryName, assembly, null);

            var imports = assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Select(m => (Method: m, Import: m.GetCustomAttribute<DllImportAttribute>()))
                .Where(i => i.Import is not null)
                .Select(i => i.Import!.EntryPoint ?? i.Method.Name)
                .Distinct()
                .ToArray();

            imports.Should().NotBeEmpty();

            var missing = imports.Where(name => !NativeLibrary.TryGetExport(library, name, out _));

            missing.Should().BeEmpty();
        }
    }
}
