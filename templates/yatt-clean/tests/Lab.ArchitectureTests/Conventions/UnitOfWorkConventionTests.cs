using System.Reflection;
using Lab.Domain.Abstractions;
using Lab.Domain.Exceptions;

namespace Lab.ArchitectureTests.Conventions;

// Règles du Unit of Work :
// - un dépôt prépare les modifications mais ne les enregistre jamais (seul IUnitOfWork a SaveChangesAsync) ;
// - chaque dépôt du domaine est exposé par IUnitOfWork ;
// - les handlers des features passent par IUnitOfWork au lieu d'injecter les dépôts.
public sealed class UnitOfWorkConventionTests
{
    private static readonly Assembly Domain = typeof(DomainException).Assembly;
    private static readonly Assembly Application = typeof(Lab.Application.DependencyInjection).Assembly;

    private static IEnumerable<Type> RepositoryInterfaces => Domain.GetTypes()
        .Where(type => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal));

    [Fact]
    public void Les_depots_n_enregistrent_pas_eux_memes()
    {
        var offenders = RepositoryInterfaces
            .Where(type => type.GetMethods().Any(method => method.Name.StartsWith("SaveChanges", StringComparison.Ordinal)))
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Ces dépôts exposent SaveChanges : passez par IUnitOfWork à la place.");
    }

    [Fact]
    public void Chaque_depot_est_expose_par_le_unit_of_work()
    {
        var exposed = typeof(IUnitOfWork).GetProperties().Select(property => property.PropertyType).ToHashSet();

        var missing = RepositoryInterfaces
            .Where(type => !exposed.Contains(type))
            .Select(type => type.FullName)
            .ToList();

        missing.ShouldBeEmpty("Ajoutez une propriété pour ces dépôts dans IUnitOfWork (et dans UnitOfWork).");
    }

    [Fact]
    public void Les_cas_d_utilisation_n_injectent_pas_les_depots_directement()
    {
        var offenders = Application.GetTypes()
            .Where(type => type.Namespace?.StartsWith("Lab.Application.Features.", StringComparison.Ordinal) == true)
            .Where(type => type.GetConstructors()
                .SelectMany(constructor => constructor.GetParameters())
                .Any(parameter => RepositoryInterfaces.Contains(parameter.ParameterType)))
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Ces handlers injectent un dépôt : injectez IUnitOfWork et utilisez sa propriété.");
    }
}
