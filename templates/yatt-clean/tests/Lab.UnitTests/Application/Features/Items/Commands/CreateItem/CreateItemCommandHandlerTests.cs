using Lab.Application.Features.Items.Commands.CreateItem;
using Lab.Domain.Exceptions;
using Lab.UnitTests.Fakes;

namespace Lab.UnitTests.Application.Features.Items.Commands.CreateItem;

// Tests du handler seul, avec des faux (dossier Fakes) : aucune base, aucun framework web, aucun pipeline.
public sealed class CreateItemCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_enregistre_l_element_et_le_renvoie()
    {
        var now = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateItemCommandHandler(unitOfWork, new FixedClock(now));

        var response = await handler.HandleAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

        var item = unitOfWork.Items.All.ShouldHaveSingleItem();
        response.ShouldBe(new CreateItemResponse(item.Id, "Lab 01", now));
    }

    [Fact]
    public async Task HandleAsync_valide_par_un_seul_enregistrement_du_unit_of_work()
    {
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateItemCommandHandler(unitOfWork, TimeProvider.System);

        await handler.HandleAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

        unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task HandleAsync_n_enregistre_rien_si_une_regle_metier_echoue()
    {
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateItemCommandHandler(unitOfWork, TimeProvider.System);

        await Should.ThrowAsync<DomainException>(
            () => handler.HandleAsync(new CreateItemCommand(""), TestContext.Current.CancellationToken));

        unitOfWork.Items.All.ShouldBeEmpty();
        unitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task HandleAsync_leve_ConflictException_si_le_titre_est_deja_utilise()
    {
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateItemCommandHandler(unitOfWork, TimeProvider.System);
        await handler.HandleAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

        // Les espaces autour sont retirés par le domaine : « Lab 01 » et «  Lab 01  » sont le même titre.
        var exception = await Should.ThrowAsync<ConflictException>(
            () => handler.HandleAsync(new CreateItemCommand("  Lab 01  "), TestContext.Current.CancellationToken));

        exception.Message.ShouldBe("Un élément porte déjà le titre « Lab 01 ».");
        unitOfWork.Items.All.ShouldHaveSingleItem();
        unitOfWork.SaveCount.ShouldBe(1);
    }
}
