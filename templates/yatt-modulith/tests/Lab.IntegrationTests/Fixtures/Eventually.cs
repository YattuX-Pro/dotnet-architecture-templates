namespace Lab.IntegrationTests.Fixtures;

/// <summary>
/// Attend qu'une condition devienne vraie. Les événements entre modules sont livrés en arrière-plan :
/// leur effet arrive « à terme », quelques centaines de millisecondes après la requête.
/// </summary>
public static class Eventually
{
    public static async Task<T> GetAsync<T>(Func<Task<T>> read, Func<T, bool> until, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (true)
        {
            var value = await read();
            if (until(value) || DateTime.UtcNow > deadline)
            {
                return value;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }
}
