using FluentValidation;
using Lab.Application.Behaviors;
using Lab.Application.Features.Items.Commands.CreateItem;

namespace Lab.UnitTests.Application.Behaviors;

// Le comportement est testé seul : « next » remplace le handler et note s'il a été appelé.
public sealed class ValidationBehaviorTests
{
    private static readonly CreateItemResponse Response = new(Guid.NewGuid(), "Lab 01", DateTimeOffset.UnixEpoch);

    private bool _nextCalled;

    private Task<CreateItemResponse> Next()
    {
        _nextCalled = true;
        return Task.FromResult(Response);
    }

    [Fact]
    public async Task Une_requete_valide_atteint_le_handler()
    {
        var behavior = new ValidationBehavior<CreateItemCommand, CreateItemResponse>([new CreateItemCommandValidator()]);

        var response = await behavior.HandleAsync(new CreateItemCommand("Lab 01"), Next, TestContext.Current.CancellationToken);

        response.ShouldBe(Response);
        _nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Une_requete_invalide_n_atteint_jamais_le_handler()
    {
        var behavior = new ValidationBehavior<CreateItemCommand, CreateItemResponse>([new CreateItemCommandValidator()]);

        var exception = await Should.ThrowAsync<ValidationException>(
            () => behavior.HandleAsync(new CreateItemCommand(""), Next, TestContext.Current.CancellationToken));

        _nextCalled.ShouldBeFalse();
        exception.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(CreateItemCommand.Title));
    }

    [Fact]
    public async Task Un_message_sans_validateur_passe_directement()
    {
        var behavior = new ValidationBehavior<CreateItemCommand, CreateItemResponse>([]);

        await behavior.HandleAsync(new CreateItemCommand(""), Next, TestContext.Current.CancellationToken);

        _nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Les_erreurs_de_tous_les_validateurs_sont_reunies()
    {
        var second = new InlineValidator<CreateItemCommand>();
        second.RuleFor(command => command.Title).Must(title => title.StartsWith("Lab", StringComparison.Ordinal));
        var behavior = new ValidationBehavior<CreateItemCommand, CreateItemResponse>([new CreateItemCommandValidator(), second]);

        var exception = await Should.ThrowAsync<ValidationException>(
            () => behavior.HandleAsync(new CreateItemCommand(""), Next, TestContext.Current.CancellationToken));

        exception.Errors.Count().ShouldBe(2);
    }
}
