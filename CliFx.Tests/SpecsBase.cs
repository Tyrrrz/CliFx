using System;
using CliFx.Infrastructure;
using CliFx.Tests.Utils.Extensions;

namespace CliFx.Tests;

public abstract class SpecsBase : IDisposable
{
    public FakeInMemoryConsole FakeConsole { get; } = new();

    public void Dispose()
    {
        FakeConsole.DumpToTestOutput();
        FakeConsole.Clear();
        FakeConsole.Dispose();
    }
}
