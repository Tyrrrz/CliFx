using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;
using CliFx.Tests.Utils.Extensions;
using CliWrap;
using CliWrap.Buffered;

namespace CliFx.Tests;

public partial class ActivationSpecs
{
    [Test]
    [Arguments("--foo")]
    [Arguments("-f")]
    public async Task I_can_pass_a_value_to_an_option_identified_by_name_or_short_name(
        string identifier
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
                        [CommandOption("foo", 'f')]
                        public string? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo);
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
            [identifier, "xyz"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("xyz");
    }

    [Test]
    [MatrixDataSource]
    public async Task I_can_pass_values_to_multiple_options_identified_by_names_or_short_names(
        [Matrix("--foo", "-f")] string fooIdentifier,
        [Matrix("--bar", "-b")] string barIdentifier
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
                        [CommandOption("foo", 'f')]
                        public string? Foo { get; set; }

                        [CommandOption("bar", 'b')]
                        public string? Bar { get; set; }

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
        var exitCode = await application.RunAsync(
            [fooIdentifier, "one", barIdentifier, "two"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = one", "Bar = two");
    }

    [Test]
    public async Task I_can_pass_values_to_multiple_options_identified_by_stacked_short_names()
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
                        [CommandOption('f')]
                        public string? Foo { get; set; }

                        [CommandOption('b')]
                        public string? Bar { get; set; }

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
        var exitCode = await application.RunAsync(
            ["-fb", "value"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = ", "Bar = value");
    }

    [Test]
    [Arguments(["--foo", "one", "two", "three"])]
    [Arguments(["-f", "one", "two", "three"])]
    // Option names are not case-sensitive
    [Arguments(["--FOO", "one", "two", "three"])]
    // Repeated options accumulate their values
    [Arguments(["--foo", "one", "--foo", "two", "--foo", "three"])]
    [Arguments(["-f", "one", "-f", "two", "-f", "three"])]
    [Arguments(["--foo", "one", "-f", "two", "--foo", "three"])]
    public async Task I_can_pass_multiple_values_to_a_sequence_based_option(string[] arguments)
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
                        [CommandOption("foo", 'f')]
                        public IReadOnlyList<string>? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            foreach (var i in Foo)
                                console.WriteLine(i);
                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(arguments, new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("one", "two", "three");
    }

    [Test]
    public async Task I_can_pass_a_negative_number_as_a_value_to_an_option()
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
                        [CommandOption("foo")]
                        public string? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo);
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
            ["--foo", "-13"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("-13");
    }

    [Test]
    public async Task I_can_pass_nothing_to_an_option_to_keep_its_default_value()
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
                        [CommandOption("foo")]
                        public string? Foo { get; set; }

                        [CommandOption("bar")]
                        public string? Bar { get; set; } = "hello";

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
        var exitCode = await application.RunAsync(
            ["--foo", "one"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("Foo = one", "Bar = hello");
    }

    [Test]
    public async Task I_can_pass_nothing_to_an_option_to_resolve_its_value_from_an_environment_variable()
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
                        [CommandOption("foo", EnvironmentVariable = "ENV_FOO")]
                        public string? Foo { get; set; }

                        [CommandOption("bar", EnvironmentVariable = "ENV_BAR")]
                        public string? Bar { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo);
                            console.WriteLine(Bar);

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
            ["--foo", "42"],
            new Dictionary<string, string> { ["ENV_FOO"] = "100", ["ENV_BAR"] = "200" }
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().ConsistOfLines("42", "200");
    }

    [Test]
    public async Task I_can_pass_nothing_to_a_sequence_based_option_to_resolve_its_value_from_an_environment_variable()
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
                        [CommandOption("foo", EnvironmentVariable = "ENV_FOO")]
                        public IReadOnlyList<string>? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            foreach (var i in Foo)
                                console.WriteLine(i);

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
            [],
            new Dictionary<string, string> { ["ENV_FOO"] = $"bar{Path.PathSeparator}baz" }
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("bar", "baz");
    }

    [Test]
    public async Task I_can_pass_nothing_to_a_scalar_option_to_resolve_its_value_from_an_environment_variable_and_ignore_path_separators()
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
                        [CommandOption("foo", EnvironmentVariable = "ENV_FOO")]
                        public string? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo);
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
            [],
            new Dictionary<string, string> { ["ENV_FOO"] = $"bar{Path.PathSeparator}baz" }
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be($"bar{Path.PathSeparator}baz");
    }

    [Test]
    [MatrixDataSource]
    public async Task I_can_try_to_pass_nothing_to_an_option_and_get_an_error_if_it_is_required(
        [Matrix("string", "IReadOnlyList<string>")] string propertyType,
        bool isNameSpecified
    )
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    $$"""
                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption("foo")]
                        public required {{propertyType}} Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            isNameSpecified ? ["--foo"] : [],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Missing required option(s)");
    }

    [Test]
    public async Task I_can_try_to_pass_a_value_to_an_option_and_get_an_error_if_it_is_not_recognized()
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
                        [CommandOption("foo")]
                        public string? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            ["--foo", "one", "--bar", "two"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Unrecognized option(s)");
    }

    [Test]
    public async Task I_can_try_to_pass_multiple_values_to_an_option_and_get_an_error_if_it_is_not_sequence_based()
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
                        [CommandOption("foo")]
                        public string? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            ["--foo", "one", "two", "three"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Expected a single argument, but provided with multiple");
    }

    [Test, Timeout(15000)]
    public async Task I_can_pass_environment_variables(CancellationToken cancellationToken)
    {
        // Ensures that the environment variables are properly obtained from
        // System.Environment when they are not provided explicitly to CommandLineApplication.

        // Arrange
        var cmd = Cli.Wrap(Dummy.Program.FilePath)
            .WithArguments("env-test")
            .WithEnvironmentVariables(e => e.Set("ENV_TARGET", "Mars"));

        // Act
        var result = await cmd.ExecuteBufferedAsync(cancellationToken);

        // Assert
        result.StandardOutput.Trim().Should().Be("Hello Mars!");
    }
}
