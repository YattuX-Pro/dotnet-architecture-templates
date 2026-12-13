using Lab.Shared.Events;

namespace Lab.UnitTests.Shared.Events;

public sealed class OutboxMessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Un_nouveau_message_est_en_attente()
    {
        var message = OutboxMessage.Create("Contoso.SomethingHappened", "{}", Now);

        message.ProcessedAt.ShouldBeNull();
        message.Attempts.ShouldBe(0);
        message.OccurredAt.ShouldBe(Now);
    }

    [Fact]
    public void Un_echec_compte_une_tentative_et_garde_l_erreur()
    {
        var message = OutboxMessage.Create("Contoso.SomethingHappened", "{}", Now);

        message.MarkFailed(new InvalidOperationException("Panne"));

        message.Attempts.ShouldBe(1);
        message.Error.ShouldBe("InvalidOperationException: Panne");
        message.ProcessedAt.ShouldBeNull();
    }

    [Fact]
    public void Une_erreur_trop_longue_est_tronquee_a_la_taille_de_la_colonne()
    {
        var message = OutboxMessage.Create("Contoso.SomethingHappened", "{}", Now);

        message.MarkFailed(new InvalidOperationException(new string('x', 5_000)));

        message.Error!.Length.ShouldBe(OutboxMessage.ErrorMaxLength);
    }

    [Fact]
    public void Une_livraison_reussie_efface_l_erreur_precedente()
    {
        var message = OutboxMessage.Create("Contoso.SomethingHappened", "{}", Now);
        message.MarkFailed(new InvalidOperationException("Panne"));

        message.MarkProcessed(Now.AddMinutes(1));

        message.ProcessedAt.ShouldBe(Now.AddMinutes(1));
        message.Error.ShouldBeNull();
    }
}
