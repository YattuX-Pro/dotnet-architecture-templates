namespace Lab.Modules.Orders;

/// <summary>
/// Les permissions du module, exprimées en scopes OAuth (<c>module:action</c>). Le module déclare lui-même
/// ses politiques dans <see cref="OrdersModule.AddOrdersModule"/> : l'hôte n'a pas à les connaître.
/// </summary>
internal static class OrdersPermissions
{
    /// <summary>Passer des commandes.</summary>
    public const string Write = "orders:write";
}
