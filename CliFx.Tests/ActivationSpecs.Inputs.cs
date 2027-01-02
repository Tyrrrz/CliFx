using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliFx.Tests.Utils;
using CliFx.Tests.Utils.Extensions;

namespace CliFx.Tests;

public partial class ActivationSpecs
{
    [Test]
    [Arguments("string", "xyz", "xyz")]
    [Arguments("object", "xyz", "xyz")]
    [Arguments("bool", "true", "True")]
    [Arguments("bool", "false", "False")]
    [Arguments("int", "32", "32")]
    [Arguments("int?", "32", "32")]
    [Arguments("double", "32.14", "32.14")]
    [Arguments("DateTimeOffset", "1995-04-28Z", "04/28/1995 00:00:00 +00:00")]
    [Arguments("TimeSpan", "12:34:56", "12:34:56")]
    public async Task I_can_pass_a_value_to_an_input_bound_to_a_property_of_a_built_in_type(
        string propertyType,
        string rawValue,
        string expectedOutput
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
                        [CommandOption('f')]
                        public {{propertyType}} Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Convert.ToString(Foo, CultureInfo.InvariantCulture));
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
            ["-f", rawValue],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be(expectedOutput);
    }

    [Test]
    public async Task I_can_pass_an_empty_value_to_an_input_bound_to_a_boolean_property_to_set_it_to_true()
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
                        public bool Foo { get; set; }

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
        var exitCode = await application.RunAsync(["-f"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("True");
    }

    [Test]
    [MatrixDataSource]
    public async Task I_can_pass_a_value_to_an_input_bound_to_an_enum_property(
        [Matrix("CustomEnum", "CustomEnum?")] string propertyType,
        [Matrix("two", "2")] string rawValue
    )
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    $$"""
                    public enum CustomEnum { One = 1, Two = 2, Three = 3 }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f')]
                        public {{propertyType}} Foo { get; set; }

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
            ["-f", rawValue],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("Two");
    }

    [Test]
    [Arguments("int?")]
    [Arguments("CustomEnum?")]
    public async Task I_can_pass_nothing_to_an_input_bound_to_a_nullable_property_to_keep_it_unset(
        string propertyType
    )
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    $$"""
                    public enum CustomEnum { One = 1, Two = 2, Three = 3 }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f')]
                        public {{propertyType}} Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo is null);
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
        stdOut.Trim().Should().Be("True");
    }

    [Test]
    [Arguments("string value")]
    [Arguments("string value, IFormatProvider formatProvider")]
    public async Task I_can_pass_a_value_to_an_input_bound_to_a_string_parsable_property(
        string parseMethodParameters
    )
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    $$"""
                    public class CustomType
                    {
                        public string Value { get; }

                        private CustomType(string value) => Value = value;

                        public static CustomType Parse({{parseMethodParameters}}) => new CustomType(value);
                    }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f')]
                        public CustomType? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo.Value);
                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["-f", "xyz"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("xyz");
    }

    [Test]
    public async Task I_can_pass_a_value_to_an_input_bound_to_a_string_constructible_property()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    public class CustomType
                    {
                        public string Value { get; }

                        public CustomType(string value) => Value = value;
                    }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f')]
                        public CustomType? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console)
                        {
                            console.WriteLine(Foo.Value);
                            return default;
                        }
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["-f", "xyz"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("xyz");
    }

    [Test]
    [Arguments("string[]")]
    [Arguments("IReadOnlyList<string>")]
    [Arguments("ICollection<string>")]
    [Arguments("List<string>")]
    [Arguments("int[]")]
    [Arguments("IReadOnlyList<int>")]
    public async Task I_can_pass_values_to_an_input_bound_to_a_sequence_based_property(
        string propertyType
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
                        [CommandOption('f')]
                        public {{propertyType}} Foo { get; set; }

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
            ["-f", "1", "13", "27"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Should().ConsistOfLines("1", "13", "27");
    }

    [Test]
    public async Task I_can_pass_a_value_to_an_input_bound_to_a_property_with_a_custom_converter()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    public class CustomConverter : ScalarInputConverter<int>
                    {
                        public override int Convert(string rawValue) =>
                            rawValue.Length;
                    }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f', Converter = typeof(CustomConverter))]
                        public int Foo { get; set; }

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
            ["-f", "hello world"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().Be(0);

        var stdOut = FakeConsole.ReadOutputString();
        stdOut.Trim().Should().Be("11");
    }

    [Test]
    public async Task I_can_try_to_pass_a_value_to_an_input_and_get_an_error_if_conversion_fails()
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
                        public int Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(
            ["-f", "12.34"],
            new Dictionary<string, string>()
        );

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task I_can_try_to_pass_a_value_to_an_input_and_get_an_error_if_validation_fails()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    public class ValidatorA : InputValidator<int>
                    {
                        public override IEnumerable<InputValidationError> Validate(int value)
                        {
                            yield break;
                        }
                    }

                    public class ValidatorB : InputValidator<int>
                    {
                        public override IEnumerable<InputValidationError> Validate(int value)
                        {
                            yield return Error("Hello world");
                        }
                    }

                    public class ValidatorC : InputValidator<int>
                    {
                        public override IEnumerable<InputValidationError> Validate(int value)
                        {
                            yield return Error("Another error");
                            yield return Error("Also an error");
                        }
                    }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption(
                            'f',
                            Validators =
                            [
                                typeof(ValidatorA),
                                typeof(ValidatorB),
                                typeof(ValidatorC)
                            ]
                        )]
                        public int Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["-f", "12"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Hello world");
        stdErr.Should().Contain("Another error");
        stdErr.Should().Contain("Also an error");
    }

    [Test]
    public async Task I_can_try_to_pass_a_value_to_an_input_bound_to_a_string_parsable_property_and_get_an_error_if_parsing_fails()
    {
        // Arrange
        var application = new CommandLineApplicationBuilder()
            .AddCommands(
                CommandCompiler.Compile(
                    // lang=csharp
                    """
                    public class CustomType
                    {
                        public string Value { get; }

                        private CustomType(string value) => Value = value;

                        public static CustomType Parse(string value) => throw new Exception("Hello world");
                    }

                    [Command]
                    public partial class Command : ICommand
                    {
                        [CommandOption('f')]
                        public CustomType? Foo { get; set; }

                        public ValueTask ExecuteAsync(IConsole console) => default;
                    }
                    """
                )
            )
            .UseConsole(FakeConsole)
            .Build();

        // Act
        var exitCode = await application.RunAsync(["-f", "bar"], new Dictionary<string, string>());

        // Assert
        exitCode.Should().NotBe(0);

        var stdErr = FakeConsole.ReadErrorString();
        stdErr.Should().Contain("Hello world");
    }
}
