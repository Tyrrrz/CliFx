using CliFx.Infrastructure;

namespace CliFx.Tests.Utils.Extensions;

internal static class ConsoleExtensions
{
    extension(FakeInMemoryConsole console)
    {
        public void DumpToTestOutput()
        {
            var testOutput = TestContext.Current.OutputWriter;

            testOutput.WriteLine("[*] Captured standard output:");
            testOutput.WriteLine(console.ReadOutputString());

            testOutput.WriteLine("[*] Captured standard error:");
            testOutput.WriteLine(console.ReadErrorString());
        }
    }
}
