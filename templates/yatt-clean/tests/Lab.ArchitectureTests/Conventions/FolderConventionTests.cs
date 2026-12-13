using System.Reflection;
using System.Text.RegularExpressions;
using Lab.Application.Messaging.Interfaces;
using Lab.ArchitectureTests.Helpers;
using Lab.Domain.Exceptions;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Conventions;

// Un rôle par dossier : chaque type vit dans le dossier (donc le namespace) de son rôle.
// Exemple : une interface de l'Application doit être dans un dossier Interfaces, un dépôt dans Repositories.
// Si vous ajoutez un nouveau rôle, créez son dossier et ajoutez sa règle ici.
//
// Exception : les cas d'utilisation de l'Application sont rangés par tranche (vertical slice) :
//   Features/<Feature>/Commands/<Cas>/  la commande <Cas>Command, son handler et ses DTO
//   Features/<Feature>/Queries/<Cas>/   la requête <Cas>Query, son handler et ses DTO
public sealed class FolderConventionTests
{
    private static readonly Assembly Domain = typeof(DomainException).Assembly;
    private static readonly Assembly Application = typeof(Lab.Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(Lab.Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Identity = typeof(Lab.Identity.DependencyInjection).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    // Calculé plutôt qu'écrit en dur : le nom « Lab » est remplacé quand on crée un projet avec le template.
    private static readonly string ApplicationNamespace = Regex.Escape(typeof(Lab.Application.DependencyInjection).Namespace!);

    public static TheoryData<string, string, string> NameSuffixRules => new()
    {
        // couche,          suffixe du nom,      dossier attendu
        { "Domain",         "Exception",         ".Exceptions" },
        { "Domain",         "Repository",        ".Repositories" },
        { "Application",    "Sender",            ".Senders" },
        { "Infrastructure", "DbContext",         ".Contexts" },
        { "Infrastructure", "Configuration",     ".Configurations" },
        { "Infrastructure", "Repository",        ".Repositories" },
        { "Infrastructure", "Initializer",       ".Initializers" },
        { "Infrastructure", "UnitOfWork",        ".UnitsOfWork" },
        { "Identity",       "DbContext",         ".Contexts" },
        { "Identity",       "Initializer",       ".Initializers" },
        { "Identity",       "Options",           ".Options" },
        { "Identity",       "TokenService",      ".Tokens" },
        { "Identity",       "Describer",         ".Localization" },
        { "Api",            "Endpoints",         ".Endpoints" },
        { "Api",            "ExceptionHandler",  ".ExceptionHandlers" },
    };

    [Theory]
    [MemberData(nameof(NameSuffixRules))]
    public void Chaque_type_est_dans_le_dossier_de_son_role(string layer, string suffix, string folder)
    {
        var result = Types.InAssembly(AssemblyOf(layer))
            .That().HaveNameEndingWith(suffix)
            .And().AreNotInterfaces()
            .Should().ResideInNamespaceEndingWith(folder)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Les_interfaces_de_l_application_sont_dans_Interfaces()
    {
        var result = Types.InAssembly(Application)
            .That().AreInterfaces()
            .Should().ResideInNamespaceEndingWith(".Interfaces")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    // Tout ce qui appartient à un cas d'utilisation (commande, requête, handler, DTO) vit dans
    // Features/<Feature>/Commands/<Cas> ou Features/<Feature>/Queries/<Cas>.
    public static TheoryData<string, string> FeatureRules => new()
    {
        // suffixe du nom,  fin du namespace attendue (expression régulière), après « Lab.Application. »
        { "Command",        @"Features\.\w+\.Commands\.\w+" },
        { "Query",          @"Features\.\w+\.Queries\.\w+" },
        { "Handler",        @"Features\.\w+\.(Commands|Queries)\.\w+" },
        { "Request",        @"Features\.\w+\.(Commands|Queries)\.\w+" },
        { "Validator",      @"Features\.\w+\.(Commands|Queries)\.\w+" },
        { "Response",       @"Features\.\w+\.(Commands|Queries)\.\w+" },
    };

    [Theory]
    [MemberData(nameof(FeatureRules))]
    public void Chaque_cas_d_utilisation_est_dans_son_dossier_de_feature(string suffix, string namespacePattern)
    {
        var result = Types.InAssembly(Application)
            .That().HaveNameEndingWith(suffix)
            .And().AreNotInterfaces()
            .Should().ResideInNamespaceMatching($"^{ApplicationNamespace}\\.{namespacePattern}$")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    // Le dossier porte le nom du cas d'utilisation : CreateItemCommand dans Commands/CreateItem,
    // GetItemQuery dans Queries/GetItem. Commands ne contient que des commandes, Queries que des requêtes.
    [Fact]
    public void Le_dossier_d_un_cas_d_utilisation_porte_son_nom()
    {
        var offenders = Messages()
            .Where(message =>
            {
                var segments = message.Namespace!.Split('.');
                var expected = segments[^2] switch
                {
                    "Commands" => segments[^1] + "Command",
                    "Queries" => segments[^1] + "Query",
                    _ => null,
                };
                return message.Name != expected;
            })
            .Select(message => message.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Rangez <Cas>Command dans Features/<Feature>/Commands/<Cas>/ et <Cas>Query dans Features/<Feature>/Queries/<Cas>/.");
    }

    // Le handler et le validateur vivent à côté de leur message, dans le même dossier.
    [Fact]
    public void Le_handler_est_dans_le_dossier_de_son_message()
    {
        var offenders = Application.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
                .Select(contract => (handler: type, message: contract.GetGenericArguments()[0])))
            .Where(pair => pair.handler.Namespace != pair.message.Namespace)
            .Select(pair => pair.handler.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Placez chaque handler dans le même dossier que sa commande ou sa requête.");
    }

    [Fact]
    public void Le_validateur_est_dans_le_dossier_de_son_message()
    {
        var offenders = Application.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(FluentValidation.IValidator<>))
                .Select(contract => (validator: type, message: contract.GetGenericArguments()[0])))
            .Where(pair => pair.validator.Namespace != pair.message.Namespace)
            .Select(pair => pair.validator.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Placez chaque validateur dans le même dossier que sa commande ou sa requête.");
    }

    private static IEnumerable<Type> Messages() => Application.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false })
        .Where(type => type.GetInterfaces().Any(contract =>
            contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>)));

    // Les comportements du pipeline sont génériques (LoggingBehavior`2) : la règle par suffixe ne les voit pas,
    // on les repère donc par l'interface qu'ils implémentent.
    [Fact]
    public void Les_comportements_du_pipeline_sont_dans_Behaviors()
    {
        var offenders = Application.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => type.GetInterfaces().Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>)))
            .Where(type => type.Namespace?.EndsWith(".Behaviors", StringComparison.Ordinal) != true)
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Ces comportements doivent être dans un dossier Behaviors.");
    }

    // Ports d'une fonctionnalité (IItemRepository) dans <Fonctionnalité>/Repositories,
    // ports communs à toutes les fonctionnalités (IUnitOfWork) dans Abstractions.
    [Fact]
    public void Les_ports_du_domaine_sont_dans_Repositories_ou_Abstractions()
    {
        var result = Types.InAssembly(Domain)
            .That().AreInterfaces()
            .Should().ResideInNamespaceEndingWith(".Repositories")
            .Or().ResideInNamespace("Lab.Domain.Abstractions")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    private static Assembly AssemblyOf(string layer) => layer switch
    {
        "Domain" => Domain,
        "Application" => Application,
        "Infrastructure" => Infrastructure,
        "Identity" => Identity,
        "Api" => Api,
        _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null),
    };
}
