using FluentValidation;
using Lab.Application;
using Lab.Application.Features.Items.Commands.CreateItem;
using Lab.Application.Features.Items.Queries.GetItem;
using Lab.Application.Messaging.Interfaces;
using Lab.Domain.Abstractions;
using Lab.UnitTests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Application.Messaging;

// Tests du médiateur avec le vrai conteneur d'injection, comme dans l'API, mais sans base.
public sealed class SenderTests
{
    [Fact]
    public async Task SendAsync_trouve_le_handler_et_renvoie_sa_reponse()
    {
        using var provider = BuildProvider(out var unitOfWork, out _);
        var sender = provider.GetRequiredService<ISender>();

        var created = await sender.SendAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);
        var read = await sender.SendAsync(new GetItemQuery(created.Id), TestContext.Current.CancellationToken);

        read.ShouldNotBeNull();
        read.Id.ShouldBe(created.Id);
        read.Title.ShouldBe(created.Title);
        unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task SendAsync_fait_passer_le_message_par_le_LoggingBehavior()
    {
        using var provider = BuildProvider(out _, out var logs);
        var sender = provider.GetRequiredService<ISender>();

        await sender.SendAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

        logs.Entries.Select(entry => entry.Message).ShouldContain("Début de CreateItemCommand");
    }

    [Fact]
    public async Task SendAsync_refuse_une_commande_invalide_avant_le_handler()
    {
        using var provider = BuildProvider(out var unitOfWork, out var logs);
        var sender = provider.GetRequiredService<ISender>();

        await Should.ThrowAsync<ValidationException>(
            () => sender.SendAsync(new CreateItemCommand(""), TestContext.Current.CancellationToken));

        unitOfWork.Items.All.ShouldBeEmpty();
        unitOfWork.SaveCount.ShouldBe(0);
        logs.Entries.Select(entry => entry.Message).ShouldContain(message => message.StartsWith("Requête CreateItemCommand invalide", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Les_comportements_s_emboitent_dans_l_ordre_d_enregistrement()
    {
        var journal = new List<string>();
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(typeof(ILogger<>), typeof(FakeLogger<>));
        services.AddScoped<IPipelineBehavior<CreateItemCommand, CreateItemResponse>>(_ => new RecordingBehavior<CreateItemCommand, CreateItemResponse>("A", journal));
        services.AddScoped<IPipelineBehavior<CreateItemCommand, CreateItemResponse>>(_ => new RecordingBehavior<CreateItemCommand, CreateItemResponse>("B", journal));
        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<ISender>().SendAsync(new CreateItemCommand("Lab 01"), TestContext.Current.CancellationToken);

        journal.ShouldBe(["A avant", "B avant", "B après", "A après"]);
    }

    private static ServiceProvider BuildProvider(out FakeUnitOfWork unitOfWork, out FakeLogger<object> logs)
    {
        unitOfWork = new FakeUnitOfWork();
        logs = new FakeLogger<object>();

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<IUnitOfWork>(unitOfWork);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(typeof(ILogger<>), typeof(SharedFakeLogger<>));
        services.AddSingleton(logs);
        return services.BuildServiceProvider();
    }
}
