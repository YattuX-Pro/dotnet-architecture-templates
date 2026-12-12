using FluentValidation;
using Lab.Api.Common.Messaging;
using Lab.Api.Features.Items.CreateItem;
using Lab.Api.Features.Items.GetItem;
using Lab.UnitTests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lab.UnitTests.Common.Messaging;

// Tests du médiateur avec le vrai conteneur d'injection, comme dans l'API, mais sans base :
// un message de test (Ping) et son handler remplacent les slices, qui ont besoin d'AppDbContext.
public sealed class SenderTests
{
    [Fact]
    public async Task SendAsync_trouve_le_handler_et_renvoie_sa_reponse()
    {
        using var provider = BuildProvider(out var handler, out _);

        var pong = await provider.GetRequiredService<ISender>().SendAsync(new Ping("Lab"), TestContext.Current.CancellationToken);

        pong.Message.ShouldBe("Pong Lab");
        handler.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task SendAsync_fait_passer_le_message_par_le_LoggingBehavior()
    {
        using var provider = BuildProvider(out _, out var logs);

        await provider.GetRequiredService<ISender>().SendAsync(new Ping("Lab"), TestContext.Current.CancellationToken);

        logs.Entries.Select(entry => entry.Message).ShouldContain("Début de Ping");
    }

    [Fact]
    public async Task SendAsync_refuse_un_message_invalide_avant_le_handler()
    {
        using var provider = BuildProvider(out var handler, out var logs);

        await Should.ThrowAsync<ValidationException>(
            () => provider.GetRequiredService<ISender>().SendAsync(new Ping(""), TestContext.Current.CancellationToken));

        handler.Calls.ShouldBe(0);
        logs.Entries.Select(entry => entry.Message).ShouldContain(message => message.StartsWith("Requête Ping invalide", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Les_comportements_s_emboitent_dans_l_ordre_d_enregistrement()
    {
        var journal = new List<string>();
        var services = new ServiceCollection();
        services.AddMessaging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(typeof(ILogger<>), typeof(FakeLogger<>));
        services.AddSingleton<IRequestHandler<Ping, Pong>>(new PingHandler());
        services.AddScoped<IPipelineBehavior<Ping, Pong>>(_ => new RecordingBehavior<Ping, Pong>("A", journal));
        services.AddScoped<IPipelineBehavior<Ping, Pong>>(_ => new RecordingBehavior<Ping, Pong>("B", journal));
        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<ISender>().SendAsync(new Ping("Lab"), TestContext.Current.CancellationToken);

        journal.ShouldBe(["A avant", "B avant", "B après", "A après"]);
    }

    [Fact]
    public void AddMessaging_enregistre_les_handlers_et_validateurs_des_slices()
    {
        var services = new ServiceCollection().AddMessaging();

        services.ShouldContain(service => service.ServiceType == typeof(IRequestHandler<CreateItemCommand, CreateItemResponse>)
            && service.ImplementationType == typeof(CreateItemHandler));
        services.ShouldContain(service => service.ServiceType == typeof(IRequestHandler<GetItemQuery, GetItemResponse>)
            && service.ImplementationType == typeof(GetItemHandler));
        services.ShouldContain(service => service.ServiceType == typeof(IValidator<CreateItemCommand>)
            && service.ImplementationType == typeof(CreateItemValidator));
    }

    private static ServiceProvider BuildProvider(out PingHandler handler, out FakeLogger<object> logs)
    {
        handler = new PingHandler();
        logs = new FakeLogger<object>();

        var services = new ServiceCollection();
        services.AddMessaging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(typeof(ILogger<>), typeof(SharedFakeLogger<>));
        services.AddSingleton(logs);
        services.AddSingleton<IRequestHandler<Ping, Pong>>(handler);
        services.AddSingleton<IValidator<Ping>, PingValidator>();
        return services.BuildServiceProvider();
    }

    internal sealed record Ping(string Name) : IRequest<Pong>;

    internal sealed record Pong(string Message);

    internal sealed class PingHandler : IRequestHandler<Ping, Pong>
    {
        public int Calls { get; private set; }

        public Task<Pong> HandleAsync(Ping request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new Pong($"Pong {request.Name}"));
        }
    }

    internal sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() => RuleFor(ping => ping.Name).NotEmpty();
    }
}
