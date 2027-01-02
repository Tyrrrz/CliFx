using System;
using AwesomeAssertions;
using CliFx.Generators;
using CliFx.Tests.Utils;

namespace CliFx.Tests;

public partial class BindingSpecs
{
    [Test]
    public void I_can_try_to_bind_multiple_parameters_and_get_an_error_if_they_have_the_same_order()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0)]
                    public required string Foo { get; set; }

                    [CommandParameter(0)]
                    public required string Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandParameterMustHaveUniqueOrder.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_a_parameter_and_get_an_error_if_its_name_is_empty()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0, Name = "")]
                    public required string Foo { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandParameterMustHaveName.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_multiple_parameters_and_get_an_error_if_they_have_the_same_name()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0, Name = "value")]
                    public required string Foo { get; set; }

                    [CommandParameter(1, Name = "value")]
                    public required string Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage($"*{DiagnosticDescriptors.CommandParameterMustHaveUniqueName.Id}*");
    }

    [Test]
    public void I_can_try_to_bind_a_non_required_parameter_and_get_an_error_if_it_is_not_last_by_order()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0)]
                    public string? Foo { get; set; }

                    [CommandParameter(1)]
                    public required string Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage(
                $"*{DiagnosticDescriptors.CommandParameterMustHaveHighestOrderIfNotRequired.Id}*"
            );
    }

    [Test]
    public void I_can_try_to_bind_a_sequence_based_parameter_and_get_an_error_if_it_is_not_last_by_order()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0)]
                    public required IReadOnlyList<string> Foo { get; set; }

                    [CommandParameter(1)]
                    public required string Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage(
                $"*{DiagnosticDescriptors.CommandParameterMustHaveHighestOrderIfSequenceBased.Id}*"
            );
    }

    [Test]
    public void I_can_try_to_bind_a_parameter_with_a_sequence_converter_and_get_an_error_if_it_is_not_last_by_order()
    {
        // Act
        var act = () =>
            CommandCompiler.Compile(
                // lang=csharp
                """
                public class IntSequenceConverter : SequenceInputConverter<int>
                {
                    public override int Convert(IReadOnlyList<string> rawValues) => rawValues.Count;
                }

                [Command]
                public partial class Command : ICommand
                {
                    [CommandParameter(0, Converter = typeof(IntSequenceConverter))]
                    public required int Foo { get; set; }

                    [CommandParameter(1)]
                    public required string Bar { get; set; }

                    public ValueTask ExecuteAsync(IConsole console) => default;
                }
                """
            );

        // Assert
        act.Should()
            .Throw<Exception>()
            .WithMessage(
                $"*{DiagnosticDescriptors.CommandParameterMustHaveHighestOrderIfSequenceBased.Id}*"
            );
    }
}
