using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;

namespace CliFx.Tests;

public class RoutingSpecs : SpecsBase
{
    [Test]
    // Default command does not have a name
    [Arguments("", "default")]
    [Arguments("cmd", "cmd")]
    [Arguments("cmd child", "cmd child")]
    public async Task I_can_execute_a_command_by_its_name(string commandName, string expectedOutput)
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    [Command]
                    public partial class DefaultCommand : ICommand
                    {
                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("default");
                            return default;
                        }
                    }

                    [Command("cmd")]
                    public partial class NamedCommand : ICommand
                    {
                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("cmd");
                            return default;
                        }
                    }

                    [Command("cmd child")]
                    public partial class NamedChildCommand : ICommand
                    {
                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("cmd child");
                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            commandName.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be(expectedOutput);
    }

    [Test]
    public async Task I_can_pass_a_command_name_as_a_parameter_after_a_double_dash_delimiter()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    [Command("cmd")]
                    public partial class NamedCommand : ICommand
                    {
                        [CommandParameter(0)]
                        public required string Value { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("cmd: " + Value);
                            return default;
                        }
                    }

                    [Command("cmd -- child")]
                    public partial class NamedChildCommand : ICommand
                    {
                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("cmd -- child");
                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            ["cmd", "--", "child"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("cmd: child");
    }
}
