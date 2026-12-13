# Événements entre modules

**Français** | [English](en/integration-events.md)

Les modules communiquent de deux façons. Ce document décrit la seconde : les **événements d'intégration**, livrés de façon fiable par un **outbox** et rendus idempotents par un **inbox**. Les décisions sont décrites dans l'[ADR-0004](adr/0004-integration-events-with-outbox.md).

| Style | Mécanisme | Quand l'utiliser | Exemple |
| --- | --- | --- | --- |
| Synchrone | Interface du projet Contracts (`ICatalogApi`) | La réponse conditionne la requête en cours | Orders vérifie que l'article existe avant d'accepter la commande |
| Asynchrone | Événement d'intégration (`OrderPlacedIntegrationEvent`) | Prévenir les autres modules d'un fait, sans attendre ni dépendre d'eux | Catalog met à jour la quantité commandée de l'article |

Avec un événement, le module qui publie ne connaît pas ses abonnés : ajouter un abonné ne modifie pas Orders.

## Le parcours d'un événement

```mermaid
sequenceDiagram
    participant C as Client
    participant O as PlaceOrderHandler (Orders)
    participant DB as PostgreSQL
    participant P as OutboxProcessor (Orders)
    participant H as OrderPlacedHandler (Catalog)
    C->>O: POST /orders
    O->>DB: une transaction : orders.orders + orders.outbox_messages
    O-->>C: 201 Created
    loop toutes les secondes
        P->>DB: lit les messages en attente (FOR UPDATE SKIP LOCKED)
        P->>H: HandleAsync(OrderPlacedIntegrationEvent)
        H->>DB: une transaction : catalog.items + catalog.inbox_messages
        P->>DB: marque le message comme livré
    end
```

1. **Publier.** Le handler ajoute l'événement au `DbContext` de son module avec `db.AddIntegrationEvent(...)`, puis appelle `SaveChangesAsync` comme d'habitude. La commande et l'événement sont écrits **dans la même transaction**, dans `orders.outbox_messages`.
2. **Livrer.** [`OutboxProcessor`](../src/Lab.Shared/Events/OutboxProcessor.cs), une tâche de fond par module, lit l'outbox à intervalle régulier. [`OutboxDispatcher`](../src/Lab.Shared/Events/OutboxDispatcher.cs) désérialise chaque message et appelle tous les handlers abonnés, dans un scope d'injection dédié.
3. **Traiter.** Le handler de Catalog met à jour l'article. Sa classe de base enregistre aussi une ligne dans `catalog.inbox_messages`, dans la même transaction.
4. **Marquer.** Si tous les handlers ont réussi, le message reçoit sa date `ProcessedAt`. Sinon, il garde son erreur et sera retenté.

## Pourquoi un outbox

Sans outbox, le handler enregistrerait la commande puis enverrait l'événement. Si l'application s'arrête entre les deux, la commande existe et l'événement est perdu. Dans l'autre ordre, l'événement part pour une commande qui n'a jamais été enregistrée.

Avec l'outbox, l'événement est une ligne de la même transaction que la commande : **pas de commande sans événement, pas d'événement sans commande**. La livraison se fait ensuite, autant de fois que nécessaire, même après un redémarrage.

## Pourquoi un inbox

La livraison est **au moins une fois** : si le handler réussit mais que l'application s'arrête avant de marquer le message, le message sera livré une seconde fois. Un handler doit donc supporter les doublons.

[`IdempotentIntegrationEventHandler<TEvent, TContext>`](../src/Lab.Shared/Events/IdempotentIntegrationEventHandler.cs) s'en charge :

1. Si `inbox_messages` contient déjà (identifiant du message, nom du handler), il ne fait rien.
2. Sinon, il appelle `HandleCoreAsync`, ajoute la ligne d'inbox, puis appelle `SaveChangesAsync` une seule fois : l'effet et la trace sont atomiques.

```csharp
internal sealed class OrderPlacedHandler(CatalogDbContext db, TimeProvider clock)
    : IdempotentIntegrationEventHandler<OrderPlacedIntegrationEvent, CatalogDbContext>(db, clock)
{
    protected override async Task HandleCoreAsync(
        OrderPlacedIntegrationEvent integrationEvent, IntegrationEventContext context, CancellationToken cancellationToken)
    {
        var item = await Db.Items.SingleOrDefaultAsync(item => item.Id == integrationEvent.ItemId, cancellationToken);
        item?.RecordOrder(integrationEvent.Quantity);   // pas de SaveChangesAsync : la classe de base s'en charge
    }
}
```

## Cohérence à terme

L'effet d'un événement arrive **après** la réponse HTTP, en général en moins d'une seconde. Juste après `POST /orders`, `GET /catalog/items/{id}` peut encore montrer l'ancienne quantité. C'est la **cohérence à terme** : acceptable pour un compteur, une notification ou une projection, pas pour une règle qui doit bloquer la requête. Dans ce cas, utilisez un appel synchrone par le contrat.

## Échecs et nouvelles tentatives

| Situation | Comportement |
| --- | --- |
| Un handler lève une exception | `Attempts` + 1, l'erreur est gardée dans `Error`, le message est retenté au passage suivant |
| `Attempts` atteint `Outbox:MaxAttempts` (5) | Le message n'est plus retenté. Il reste dans l'outbox avec son erreur, et un log `Error` est écrit |
| Aucun module n'écoute l'événement | Le message est marqué comme livré, sans rien appeler |
| La base est indisponible | Le passage est journalisé et retenté ; l'API continue de fonctionner |
| Plusieurs instances de l'API | `FOR UPDATE SKIP LOCKED` : chaque message n'est traité que par une instance à la fois |

Pour examiner les messages abandonnés :

```sql
SELECT "Id", "Type", "Attempts", "Error", "OccurredAt"
FROM orders.outbox_messages
WHERE "ProcessedAt" IS NULL AND "Attempts" >= 5;
```

Après correction, remettez `"Attempts"` à 0 pour qu'un message soit relivré. Pensez aussi à purger régulièrement les messages livrés (`"ProcessedAt" < now() - interval '7 days'`) dans les tables `outbox_messages` et `inbox_messages`.

## Réglages

| Clé | Défaut | Rôle |
| --- | --- | --- |
| `Outbox:Enabled` | `true` | `false` coupe la livraison (les événements restent dans l'outbox) |
| `Outbox:PollingIntervalMilliseconds` | `1000` | Intervalle entre deux lectures de l'outbox |
| `Outbox:BatchSize` | `20` | Messages lus par passage ; un lot plein est suivi d'un autre sans attendre |
| `Outbox:MaxAttempts` | `5` | Tentatives avant abandon |

Les valeurs sont validées au démarrage.

## Ajouter un événement

1. **Définir l'événement** dans le projet Contracts du module qui le publie, sous forme de record immuable nommé `<Fait>IntegrationEvent` :

   ```csharp
   namespace Lab.Modules.Catalog.Contracts;

   public sealed record ItemRenamedIntegrationEvent(Guid ItemId, string Title);
   ```

   C'est un contrat : ajoutez des propriétés, n'en retirez ni n'en renommez aucune. Les messages déjà écrits doivent rester lisibles.

2. **Publier** depuis le handler, avant `SaveChangesAsync` :

   ```csharp
   db.AddIntegrationEvent(new ItemRenamedIntegrationEvent(item.Id, item.Title), clock.GetUtcNow());
   await db.SaveChangesAsync(cancellationToken);
   ```

3. **S'abonner** dans un autre module : référencez le projet Contracts du module qui publie, puis ajoutez un handler dans `IntegrationEvents/` qui dérive de `IdempotentIntegrationEventHandler<TEvent, TContext>`. Il est découvert par `AddModuleComponents` : rien à brancher.

4. **Tester** avec un test d'intégration qui attend l'effet (`Eventually.GetAsync`), comme [`OrderPlacedEventTests`](../tests/Lab.IntegrationTests/Events/OrderPlacedEventTests.cs).

Les tests d'architecture vérifient qu'un module ne s'abonne qu'à des événements définis dans des Contracts, et que ces événements sont immuables.

## Aller plus loin

L'outbox livre les événements **dans le processus**. Si un module devient un service séparé, gardez l'outbox et remplacez la livraison en mémoire par l'envoi vers un broker (RabbitMQ, Azure Service Bus, Kafka) : le code qui publie ne change pas.
