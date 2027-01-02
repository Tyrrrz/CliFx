using System;
using AwesomeAssertions;
using CliFx.Generators;
using CliFx.Tests.Utils;

namespace CliFx.Tests;

public partial class BindingSpecs
{
    [Test]
    public void I_can_try_to_bind_a_command_and_get_an_error_if_its_type_is_not_partial()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public class Command : ICommand
                {
                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandTypeMustBePartial.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_a_command_and_get_an_error_if_its_type_does_not_implement_ICommand()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command
                {
                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandTypeMustImplementICommand.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_multiple_commands_and_get_an_error_if_they_have_the_same_name()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command("cmd")]
                public partial class FirstCommand : ICommand
                {
                    public ValueTask ExecuteAsync(IConsole console) => default;
                }

                [Command("cmd")]
                public partial class SecondCommand : ICommand
                {
                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandMustHaveUniqueName.Id}*");
    }
}
