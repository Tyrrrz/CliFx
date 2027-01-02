using System;
using System.Linq;
using AwesomeAssertions;
using CliFx.Binding;
using CliFx.Generators;
using CliFx.Tests.Utils;

namespace CliFx.Tests;

public partial class BindingSpecs
{
    [Test]
    public void I_can_try_to_bind_an_option_and_get_an_error_if_its_name_is_invalid()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption("1option")]
                    public string? Option { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandOptionMustHaveValidName.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_an_option_and_get_an_error_if_its_short_name_is_invalid()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption('1')]
                    public string? Option { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandOptionMustHaveValidShortName.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_an_option_and_get_an_error_if_it_has_no_name_or_short_name()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption("")]
                    public string? Option { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandOptionMustHaveNameOrShortName.Id}*");
    }

    [Test]
    [Arguments("help", nameof(ICommandWithHelpOption.IsHelpRequested))]
    [Arguments("version", nameof(ICommandWithVersionOption.IsVersionRequested))]
    public void I_can_bind_an_option_that_shadows_a_built_in_option_and_the_latter_is_not_auto_generated(
        string optionName,
        string builtInPropertyName
    )
    {
        // Act
        var command = CommandCompiler
            .Compile(
                // lang=csharp
                $$"""
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption("{{optionName}}")]
                    public bool CustomOption { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            )
            .Single();

        // Assert
        command
            .Inputs.OfType<CommandOptionDescriptor>()
            .Should()
            .NotContain(o =>
                string.Equals(o.Property.Name, builtInPropertyName, StringComparison.Ordinal)
            );
    }

    [Test]
    [Arguments("\"help\"")]
    [Arguments("'h'")]
    public void I_can_try_to_bind_an_option_and_get_a_warning_if_it_shadows_the_built_in_help_option(
        string identifier
    )
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                $$"""
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption({{identifier}})]
                    public bool CustomOption { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """,
                treatWarningsAsErrors: true
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage(
                $"*{DiagnosticDescriptors.CommandOptionShadowsConventionalHelpOption.Id}*"
            );
    }

    [Test]
    public void I_can_try_to_bind_an_option_and_get_a_warning_if_it_shadows_the_built_in_version_option()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption("version")]
                    public bool CustomOption { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """,
                treatWarningsAsErrors: true
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage(
                $"*{DiagnosticDescriptors.CommandOptionShadowsConventionalVersionOption.Id}*"
            );
    }

    [Test]
    public void I_can_try_to_implement_the_built_in_help_option_and_get_an_error_if_its_property_is_not_bound()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand, ICommandWithHelpOption
                {
                    public bool IsHelpRequested { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandHelpOptionPropertyMustBeBound.Id}*");
    }

    [Test]
    public void I_can_try_to_implement_the_built_in_version_option_and_get_an_error_if_its_property_is_not_bound()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand, ICommandWithVersionOption
                {
                    public bool IsVersionRequested { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandVersionOptionPropertyMustBeBound.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_multiple_options_and_get_an_error_if_they_have_the_same_name()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption("foo")]
                    public string? Foo { get; set; }

                    [CommandOption("foo")]
                    public string? Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandOptionMustHaveUniqueName.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_multiple_options_and_get_an_error_if_they_have_the_same_short_name()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandOption('f')]
                    public string? Foo { get; set; }

                    [CommandOption('f')]
                    public string? Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandOptionMustHaveUniqueShortName.Id}*");
    }
}
