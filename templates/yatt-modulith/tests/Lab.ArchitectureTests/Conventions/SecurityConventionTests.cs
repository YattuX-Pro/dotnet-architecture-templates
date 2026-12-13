using System.Reflection;
using Lab.ArchitectureTests.Helpers;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Conventions;

// Toute la sécurité est à un seul endroit : Lab.Api/Security, dans l'hôte. C'est lui seul qui connaît les jetons, les claims
// et le serveur d'authentification ; changer de fournisseur ne touche aucun module.
// Les modules ne voient que le contrat de Lab.Shared/Security : ICurrentUser, AddPermissionPolicies et leurs noms de permissions.
public sealed class SecurityConventionTests
{
    // Les jetons, les claims et l'authentification.
    private static readonly string[] IdentityTypes =
    [
        "System.Security.Claims",
        "System.IdentityModel",
        "Microsoft.IdentityModel",
        "Microsoft.AspNetCore.Authentication",
        "Microsoft.AspNetCore.Authorization",
    ];

    // Lire l'utilisateur dans la requête HTTP, en contournant ICurrentUser.
    private static readonly string[] HttpContextTypes =
    [
        "Microsoft.AspNetCore.Http.HttpContext",
        "Microsoft.AspNetCore.Http.IHttpContextAccessor",
    ];

    public static TheoryData<string> ModulesAndContracts()
    {
        var data = new TheoryData<string>();
        foreach (var assembly in Solution.Modules.Concat(Solution.Contracts))
        {
            data.Add(assembly.GetName().Name!);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModulesAndContracts))]
    public void Un_module_ne_connait_ni_les_jetons_ni_les_claims_ni_la_requete_HTTP(string assemblyName)
    {
        var result = Types.InAssembly(Assembly.Load(assemblyName))
            .ShouldNot().HaveDependencyOnAny([.. IdentityTypes, .. HttpContextTypes])
            .GetResult();

        result.IsSuccessful.ShouldBeTrue("Injectez ICurrentUser et déclarez vos permissions avec AddPermissionPolicies : " + result.FailingTypesMessage());
    }

    [Fact]
    public void Dans_le_noyau_partage_seul_Security_connait_les_claims()
    {
        var result = Types.InAssembly(Solution.Shared)
            .That().DoNotResideInNamespace($"{Solution.Shared.GetName().Name}.Security")
            .ShouldNot().HaveDependencyOnAny(IdentityTypes)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Dans_l_hote_seul_Security_connait_les_jetons_et_les_claims()
    {
        var result = Types.InAssembly(Solution.Host)
            .That().DoNotResideInNamespace($"{Solution.Host.GetName().Name}.Security")
            .ShouldNot().HaveDependencyOnAny(IdentityTypes)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }
}
