using System;
using System.Threading.Tasks;
using CliFx.Binding;
using CliFx.Infrastructure;

namespace CliFx.Tests.Dummy.Commands;

[Command("cancel-test")]
public partial class CancellationTestCommand : ICommand
{
    public async ValueTask ExecuteAsync(IConsole console)
    {
        var cancellationToken = console.RegisterCancellationHandler();

        try
        {
            console.WriteLine("Started.");

            await Task.Delay(TimeSpan.FromSeconds(20), cancellationToken);

            console.WriteLine("Completed.");
        }
        catch (OperationCanceledException)
        {
            console.WriteLine("Cancelled.");
            throw;
        }
    }
}
