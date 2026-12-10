using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;

namespace CliFx.Tests;

public class RoutingSpecs : SpecsBase
{
    [Test]
    public async Task I_can_execute_the_default_command()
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
        var exitCode = await application.RunAsync([], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("default");
    }

    [Test]
    public async Task I_can_execute_a_named_command()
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
        var exitCode = await application.RunAsync(["cmd"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("cmd");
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

    [Test]
    public async Task I_can_execute_a_nested_named_command()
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
            ["cmd", "child"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("cmd child");
    }
}
