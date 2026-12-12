using FluentValidation;
using FluentValidation.Results;
using Lab.Application.Behaviors;
using Lab.Application.Features.Items.Commands.CreateItem;
using Lab.Domain.Exceptions;
using Lab.UnitTests.Fakes;
using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Application.Behaviors;

// Le comportement est testé seul : « next » remplace le handler par une simple fonction.
public sealed class LoggingBehaviorTests
{
    private static readonly CreateItemCommand Command = new("Lab 01");
    private static readonly CreateItemResponse Response = new(Guid.NewGuid(), "Lab 01", DateTimeOffset.UnixEpoch);

    private readonly FakeLogger<LoggingBehavior<CreateItemCommand, CreateItemResponse>> _logger = new();
    private readonly LoggingBehavior<CreateItemCommand, CreateItemResponse> _behavior;

    public LoggingBehaviorTests() => _behavior = new(_logger, TimeProvider.System);

    [Fact]
    public async Task Journalise_le_debut_et_la_fin_avec_le_nom_du_message()
    {
        var response = await _behavior.HandleAsync(Command, () => Task.FromResult(Response), TestContext.Current.CancellationToken);

        response.ShouldBe(Response);
        _logger.Entries.Count.ShouldBe(2);
        _logger.Entries.ShouldAllBe(entry => entry.Level == LogLevel.Information);
        _logger.Entries[0].Message.ShouldBe("Début de CreateItemCommand");
        _logger.Entries[1].Message.ShouldStartWith("Fin de CreateItemCommand en ");
    }

    [Fact]
    public async Task Une_regle_metier_non_respectee_est_un_avertissement_et_l_exception_continue()
    {
        var error = new DomainException("Le titre est obligatoire.");

        var thrown = await Should.ThrowAsync<DomainException>(
            () => _behavior.HandleAsync(Command, () => throw error, TestContext.Current.CancellationToken));

        thrown.ShouldBeSameAs(error);
        var last = _logger.Entries[^1];
        last.Level.ShouldBe(LogLevel.Warning);
        last.Exception.ShouldBeSameAs(error);
        last.Message.ShouldContain("Le titre est obligatoire.");
    }

    public static TheoryData<Exception> ClientErrors => new()
    {
        new NotFoundException("Item", 42),
        new ConflictException("Un élément porte déjà le titre « Lab 01 »."),
    };

    [Theory]
    [MemberData(nameof(ClientErrors))]
    public async Task Introuvable_ou_conflit_est_un_avertissement_et_l_exception_continue(Exception error)
    {
        var thrown = await Should.ThrowAsync<Exception>(
            () => _behavior.HandleAsync(Command, () => throw error, TestContext.Current.CancellationToken));

        thrown.ShouldBeSameAs(error);
        var last = _logger.Entries[^1];
        last.Level.ShouldBe(LogLevel.Warning);
        last.Exception.ShouldBeSameAs(error);
        last.Message.ShouldStartWith("CreateItemCommand refusé après ");
        last.Message.ShouldEndWith(": " + error.Message);
    }

    [Fact]
    public async Task Une_requete_invalide_est_un_avertissement_avec_les_erreurs()
    {
        var error = new ValidationException([new ValidationFailure("Title", "Le titre est obligatoire.")]);

        await Should.ThrowAsync<ValidationException>(
            () => _behavior.HandleAsync(Command, () => throw error, TestContext.Current.CancellationToken));

        var last = _logger.Entries[^1];
        last.Level.ShouldBe(LogLevel.Warning);
        last.Message.ShouldStartWith("Requête CreateItemCommand invalide après ");
        last.Message.ShouldEndWith(": Le titre est obligatoire.");
    }

    [Fact]
    public async Task Une_autre_exception_est_une_erreur_et_l_exception_continue()
    {
        var error = new InvalidOperationException("Base indisponible");

        await Should.ThrowAsync<InvalidOperationException>(
            () => _behavior.HandleAsync(Command, () => throw error, TestContext.Current.CancellationToken));

        var last = _logger.Entries[^1];
        last.Level.ShouldBe(LogLevel.Error);
        last.Exception.ShouldBeSameAs(error);
        last.Message.ShouldStartWith("Échec de CreateItemCommand après ");
    }
}
