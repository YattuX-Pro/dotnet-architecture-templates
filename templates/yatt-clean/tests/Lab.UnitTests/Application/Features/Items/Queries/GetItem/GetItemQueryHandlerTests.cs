using Lab.Application.Features.Items.Queries.GetItem;
using Lab.Domain.Exceptions;
using Lab.Domain.Items.Entities;
using Lab.UnitTests.Fakes;

namespace Lab.UnitTests.Application.Features.Items.Queries.GetItem;

public sealed class GetItemQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_renvoie_l_element_existant()
    {
        var unitOfWork = new FakeUnitOfWork();
        var item = Item.Create("Lab 01", DateTimeOffset.UnixEpoch);
        unitOfWork.Items.Add(item);
        var handler = new GetItemQueryHandler(unitOfWork);

        var response = await handler.HandleAsync(new GetItemQuery(item.Id), TestContext.Current.CancellationToken);

        response.ShouldBe(new GetItemResponse(item.Id, "Lab 01", DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public async Task HandleAsync_leve_NotFoundException_si_l_element_n_existe_pas()
    {
        var unitOfWork = new FakeUnitOfWork();
        var handler = new GetItemQueryHandler(unitOfWork);
        var id = Guid.NewGuid();

        var exception = await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new GetItemQuery(id), TestContext.Current.CancellationToken));

        exception.ResourceName.ShouldBe("Item");
        exception.Key.ShouldBe(id);
        unitOfWork.SaveCount.ShouldBe(0);
    }
}
