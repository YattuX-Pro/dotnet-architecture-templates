using System.Reflection;
using Lab.Api.Common.Endpoints;
using Lab.ArchitectureTests.Helpers;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Conventions;

// Toute la sécurité est à un seul endroit : Common/Security. C'est lui seul qui connaît les jetons, les claims
// et le serveur d'authentification ; changer de fournisseur ne touche ni les slices, ni le domaine, ni le reste de Common.
// Une slice qui a besoin de l'utilisateur injecte ICurrentUser ; un endpoint exige une permission avec RequireAuthorization.
public sealed class SecurityConventionTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly string RootNamespace = typeof(IEndpoint).Namespace![..typeof(IEndpoint).Namespace!.IndexOf(".Common", StringComparison.Ordinal)];

    // Les jetons, les claims et l'authentification : réservés à Common/Security.
    private static readonly string[] IdentityTypes =
    [
        "System.Security.Claims",
        "System.IdentityModel",
        "Microsoft.IdentityModel",
        "Microsoft.AspNetCore.Authentication",
        "Microsoft.AspNetCore.Authorization",
    ];

    [Fact]
    public void Seul_Common_Security_connait_les_jetons_et_les_claims()
    {
        var result = Types.InAssembly(Api)
            .That().DoNotResideInNamespace($"{RootNamespace}.Common.Security")
            .ShouldNot().HaveDependencyOnAny(IdentityTypes)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Les_slices_et_le_domaine_ne_lisent_pas_la_requete_HTTP_pour_connaitre_l_utilisateur()
    {
        var result = Types.InAssembly(Api)
            .That().ResideInNamespace($"{RootNamespace}.Features")
            .Or().ResideInNamespace($"{RootNamespace}.Domain")
            .ShouldNot().HaveDependencyOnAny("Microsoft.AspNetCore.Http.HttpContext", "Microsoft.AspNetCore.Http.IHttpContextAccessor")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue("Injectez ICurrentUser : " + result.FailingTypesMessage());
    }
}
