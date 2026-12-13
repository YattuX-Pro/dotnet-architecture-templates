using Lab.Domain.Exceptions;
using Lab.ArchitectureTests.Helpers;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Layers;

// La règle de dépendance de la Clean Architecture, vérifiée à chaque build :
// Domain <- Application <- Infrastructure <- Api, et Application <- Identity <- Api.
// Infrastructure et Identity sont deux adaptateurs voisins : aucun ne connaît l'autre.
public sealed class LayerDependencyTests
{
    private const string ApplicationNs = "Lab.Application";
    private const string InfrastructureNs = "Lab.Infrastructure";
    private const string IdentityNs = "Lab.Identity";
    private const string ApiNs = "Lab.Api";

    [Fact]
    public void Domain_ne_depend_d_aucune_autre_couche_ni_d_aucun_framework()
    {
        var result = Types.InAssembly(typeof(DomainException).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNs, InfrastructureNs, IdentityNs, ApiNs, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Mapster", "FluentValidation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Application_ne_depend_ni_de_l_infrastructure_ni_d_identity_ni_de_l_api()
    {
        // Ni Lab.Identity ni ASP.NET Core Identity (Microsoft.AspNetCore.Identity) : l'Application ne voit
        // que ses propres interfaces (IIdentityService, ITokenService, ICurrentUser).
        var result = Types.InAssembly(typeof(Lab.Application.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNs, IdentityNs, ApiNs, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Microsoft.Extensions.Identity", "Microsoft.IdentityModel")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Infrastructure_ne_depend_ni_d_identity_ni_de_l_api()
    {
        var result = Types.InAssembly(typeof(Lab.Infrastructure.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(IdentityNs, ApiNs)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Identity_ne_depend_ni_de_l_infrastructure_ni_de_l_api()
    {
        var result = Types.InAssembly(typeof(Lab.Identity.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNs, ApiNs)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Identity_ne_depend_pas_du_domaine()
    {
        // Les comptes ne sont pas des entités métier : Identity implémente les ports de l'Application,
        // il ne manipule ni les agrégats ni le Unit of Work.
        var result = Types.InAssembly(typeof(Lab.Identity.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOn("Lab.Domain")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

}
