using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;
using CliFx.Tests.Utils.Extensions;

namespace CliFx.Tests;

public partial class ActivationSpecs
{
    [Test]
    public async Task I_can_pass_a_value_to_a_parameter()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required string Bar { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("Foo = " + Foo);
                            console.WriteLine("Bar = " + Bar);

                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["one", "two"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = one", "Bar = two");
    }

    [Test]
    public async Task I_can_pass_multiple_values_to_a_sequence_based_parameter()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required string Bar { get; set; }

                        [CommandParameter(2)]
                        public required IReadOnlyList<string> Baz { get; set; }

                        [CommandOption("boo")]
                        public string? Boo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("Foo = " + Foo);
                            console.WriteLine("Bar = " + Bar);

                            foreach (var i in Baz)
                                console.WriteLine("Baz = " + i);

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
            ["one", "two", "three", "four", "five", "--boo", "xxx"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut
            .Should()
            .ConsistOfLines("Foo = one", "Bar = two", "Baz = three", "Baz = four", "Baz = five");
    }

    [Test]
    public async Task I_can_pass_nothing_to_a_non_required_parameter_to_keep_its_default_value()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public string? Bar { get; set; } = "xyz";

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("Foo = " + Foo);
                            console.WriteLine("Bar = " + Bar);

                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["abc"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = abc", "Bar = xyz");
    }

    [Test]
    public async Task I_can_pass_values_that_look_like_options_to_parameters_after_a_double_dash_delimiter()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required string Bar { get; set; }

                        [CommandOption("baz")]
                        public string? Baz { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine("Foo = " + Foo);
                            console.WriteLine("Bar = " + Bar);
                            console.WriteLine("Baz = " + Baz);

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
            ["--baz", "qux", "--", "one", "--two"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = one", "Bar = --two", "Baz = qux");
    }

    [Test]
    public async Task I_can_pass_parameters_before_and_after_an_option_and_a_double_dash_delimiter()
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
                        [CommandParameter(0)]
                        public required IReadOnlyList<string> Foo { get; set; }

                        [CommandOption("baz")]
                        public string? Baz { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            foreach (var value in Foo)
                                console.WriteLine("Foo = " + value);

                            console.WriteLine("Baz = " + Baz);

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
            ["one", "--baz", "qux", "--", "--", "-three"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = one", "Foo = --", "Foo = -three", "Baz = qux");
    }

    [Test]
    public async Task I_can_try_to_pass_nothing_to_a_required_parameter_and_get_an_error()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required string Bar { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["one"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Missing required parameter(s)");
    }

    [Test]
    public async Task I_can_try_to_pass_nothing_to_a_required_sequence_based_parameter_and_get_an_error()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required IReadOnlyList<string> Bar { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["one"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Missing required parameter(s)");
    }

    [Test]
    public async Task I_can_try_to_pass_too_many_values_to_parameters_and_get_an_error()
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
                        [CommandParameter(0)]
                        public required string Foo { get; set; }

                        [CommandParameter(1)]
                        public required string Bar { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            ["one", "two", "three"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Unrecognized parameter(s)");
    }
}
