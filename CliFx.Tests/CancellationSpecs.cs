using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;
using CliFx.Tests.Utils.Extensions;
using CliWrap;

namespace CliFx.Tests;

public class CancellationSpecs : SpecsBase
{
    [Test, Timeout(15000)]
    public async Task I_can_listen_to_the_interrupt_signal(CancellationToken cancellationToken)
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        var readyTcs = new TaskCompletionSource();
        var stdOutLines = new List<string>();

        var cmd =
            Cli.Wrap(Dummy.Program.FilePath).WithArguments("cancel-test")
            | PipeTarget.ToDelegate(line =>
            {
                stdOutLines.Add(line);

                if (line.Contains("Started.", StringComparison.OrdinalIgnoreCase))
                    readyTcs.TrySetResult();
            });

        // Act
        var task = cmd.ExecuteAsync(
            // Forceful cancellation
            cancellationToken,
            // Graceful cancellation
            cts.Token
        );

        // Wait for the command to register its cancellation handler before sending the signal.
        // Otherwise, the process would be terminated without handling it.
        await readyTcs.Task.WaitAsync(cancellationToken);
        await cts.CancelAsync();

        var act = async () => await task;

        // Assert
        (await act.Should().ThrowAsync<OperationCanceledException>())
            .Which.CancellationToken.Should()
            .Be(cts.Token);

        stdOutLines.Should().Equal("Started.", "Cancelled.");
    }

    [Test]
    [Arguments("00:00:00")]
    [Arguments("00:00:00.2")]
    public async Task I_can_listen_to_the_interrupt_signal_when_running_against_a_fake_console(
        TimeSpan delay
    )
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    [Command]
                    public partial class Command : ICommand
                    {
                        public async ValueTask ExecuteAsync(IConsole console)
                        {
                            try
                            {
                                console.WriteLine("Started.");

                                await Task.Delay(
                                    TimeSpan.FromSeconds(3),
                                    console.RegisterCancellationHandler()
                                );

                                console.WriteLine("Completed.");
                            }
                            catch (OperationCanceledException)
                            {
                                console.WriteLine("Cancelled.");
                                throw;
                            }
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        FakeConsole.RequestCancellation(delay);

        // Act
        var exitCode = await application.RunAsync([], new Dictionary<string, string>());

        // Assert
        exitCode.Should().NotBe(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().ConsistOfLines("Started.", "Cancelled.");
    }
}
