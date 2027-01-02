using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Infrastructure;
using CliFx.Tests.Utils;
using CliFx.Tests.Utils.Extensions;
using CliWrap;
using Microsoft.CodeAnalysis;

namespace CliFx.Tests;

public class ApplicationSpecs : SpecsBase
{
    [Test]
    public async Task I_can_create_an_application_with_the_default_configuration()
    {
        // Act
        var application = new CommandLineApplicationBuilder().AddCommandsFromThisAssembly().Build();

        var exitCode = await application.RunAsync([], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);
    }

    [Test]
    public async Task I_can_create_an_application_with_a_custom_configuration()
    {
        // Act
        var application = new CommandLineApplicationBuilder()
            .SetTitle("My App")
            .SetVersion("1.0.0")
            .SetDescription("This is my app.")
            .SetExecutableName("myapp")
            .AddCommand(NoOpCommand.Descriptor)
            .AddCommands([NoOpCommand.Descriptor])
            .AllowDebugMode()
            .AllowPreviewMode()
            .UseConsole(FakeConsole)
            .UseTypeInstantiator(new DefaultTypeInstantiator())
            .Build();

        var exitCode = await application.RunAsync([], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);
    }

    [Test]
    public void I_can_create_an_application_without_a_configuration()
    {
        // Act
        var commands = CommandCompiler.Compile(
            // lang=csharp
            """
            [Command]
            public partial class DefaultCommand : ICommand
            {
                public ValueTask ExecuteAsync(IConsole console) => default;
            }
            """,
            OutputKind.ConsoleApplication
        );

        // Assert
        commands[0].Type.Assembly.EntryPoint.Should().NotBeNull();
    }

    [Test, Timeout(15000)]
    public async Task I_can_use_an_environment_variable_to_make_the_application_wait_for_a_debugger_to_attach(
        CancellationToken cancellationToken
    )
    {
        // Arrange
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var stdOutLines = new List<string>();

        // We can't actually attach a debugger, but we can ensure that the process is waiting for one
        void HandleStdOut(string line)
        {
            stdOutLines.Add(line);

            // Kill the process once it writes the output we expect
            if (line.Contains("Attach a debugger to", StringComparison.OrdinalIgnoreCase))
                cts.Cancel();
        }

        var cmd =
            Cli.Wrap(Dummy.Program.FilePath)
                .WithEnvironmentVariables(e => e.Set("CLIFX_DEBUG", "true")) | HandleStdOut;

        // Act
        try
        {
            await cmd.ExecuteAsync(cts.Token);
        }
        catch (OperationCanceledException ex) when (ex.CancellationToken == cts.Token)
        {
            // The process never exits on its own while waiting for a debugger, so we have to kill it
        }

        // Assert
        stdOutLines.Should().ContainMatch("Attach a debugger to*");
    }

    [Test]
    public async Task I_can_use_an_environment_variable_to_make_the_application_print_the_parsed_command_input()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    [Command("cmd")]
                    public partial class Command : ICommand
                    {
                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .AllowPreviewMode()
            .Build();

        // Act
        await application.RunAsync(
            // Above command doesn't support these inputs, so the exit code
            // will be non-zero, but it's not relevant to this test.
            ["cmd", "param", "-abc", "--option", "foo"],
            new Dictionary<string, string> { ["CLIFX_PREVIEW"] = "true" }
        );

        // Assert
        var stdOut = FakeConsole.ReadOutputString();
        stdOut
            .Should()
            .ContainAllInOrder("cmd", "|<param>|", "|-a|", "|-b|", "|-c|", "|--option <foo>|");
    }
}
