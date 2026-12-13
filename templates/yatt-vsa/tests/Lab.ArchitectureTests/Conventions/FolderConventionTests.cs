using System.Reflection;
using Lab.Api.Common.Messaging;
using Lab.ArchitectureTests.Helpers;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Conventions;

// Le code technique partagé (Common/) suit la règle « un rôle par dossier ».
// Si vous ajoutez un nouveau rôle, créez son dossier sous Common/ et ajoutez sa règle ici.
public sealed class FolderConventionTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;

    public static TheoryData<string, string> NameSuffixRules => new()
    {
        // suffixe du nom,     dossier attendu
        { "ExceptionHandler",  ".Common.ExceptionHandlers" },
        { "DbContext",         ".Common.Persistence" },
        { "Configuration",     ".Common.Persistence.Configurations" },
        { "Initializer",       ".Common.Persistence.Initializers" },
        { "Sender",            ".Common.Messaging" },
        { "ModelSnapshot",     ".Common.Persistence.Migrations" },
    };

    [Theory]
    [MemberData(nameof(NameSuffixRules))]
    public void Chaque_type_technique_est_dans_le_dossier_de_son_role(string suffix, string folder)
    {
        var result = Types.InAssembly(Api)
            .That().HaveNameEndingWith(suffix)
            .And().AreNotInterfaces()
            .Should().ResideInNamespaceEndingWith(folder)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Les_exceptions_sont_dans_Common_Exceptions()
    {
        var offenders = Api.GetTypes()
            .Where(type => type.IsAssignableTo(typeof(Exception)))
            .Where(type => type.Namespace?.EndsWith(".Common.Exceptions", StringComparison.Ordinal) != true)
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Les exceptions partagées vivent dans Common/Exceptions, à côté de leur traduction en ProblemDetails.");
    }

    // Les comportements du pipeline sont génériques (LoggingBehavior`2) : on les repère par leur interface.
    [Fact]
    public void Les_comportements_du_pipeline_sont_dans_Common_Behaviors()
    {
        var offenders = Api.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => type.GetInterfaces().Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>)))
            .Where(type => type.Namespace?.EndsWith(".Common.Behaviors", StringComparison.Ordinal) != true)
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Ces comportements doivent être dans Common/Behaviors.");
    }

    // Les migrations EF Core sont générées (dotnet ef migrations add) : elles vont toutes au même endroit.
    [Fact]
    public void Les_migrations_sont_dans_Common_Persistence_Migrations()
    {
        var result = Types.InAssembly(Api)
            .That().Inherit(typeof(Microsoft.EntityFrameworkCore.Migrations.Migration))
            .Should().ResideInNamespaceEndingWith(".Common.Persistence.Migrations")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }
}
