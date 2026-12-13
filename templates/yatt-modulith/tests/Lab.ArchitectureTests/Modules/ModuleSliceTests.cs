using System.Reflection;
using System.Text.RegularExpressions;
using FluentValidation;
using Lab.ArchitectureTests.Helpers;
using Lab.Shared.Endpoints;
using Lab.Shared.Messaging;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Modules;

// À l'intérieur d'un module, les cas d'utilisation sont des vertical slices :
// Features/<Cas>/ contient <Cas>Endpoint, <Cas>Command ou <Cas>Query, son handler, son validateur et sa réponse,
// et une slice ne dépend d'aucune autre slice.
public sealed class ModuleSliceTests
{
    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Une_slice_ne_depend_d_aucune_autre_slice(string module)
    {
        var assembly = Solution.Module(module);
        var slices = SliceNamespaces(assembly);
        var problems = new List<string>();

        foreach (var slice in slices)
        {
            // Noms complets de types, pas namespaces : la slice CreateItem n'est pas la slice CreateItemBatch.
            var otherSliceTypes = assembly.GetTypes()
                .Where(type => !type.IsNested && type.Namespace is { } ns && ns != slice && slices.Contains(ns))
                .Select(type => type.FullName!)
                .ToArray();
            if (otherSliceTypes.Length == 0)
            {
                continue;
            }

            var result = Types.InAssembly(assembly)
                .That().ResideInNamespaceMatching($"^{Regex.Escape(slice)}$")
                .ShouldNot().HaveDependencyOnAny(otherSliceTypes)
                .GetResult();
            if (!result.IsSuccessful)
            {
                problems.Add(result.FailingTypesMessage());
            }
        }

        problems.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Tous_les_types_de_Features_sont_dans_une_slice(string module)
    {
        var assembly = Solution.Module(module);
        var features = $"{assembly.GetName().Name}.Features";

        var offenders = assembly.GetTypes()
            .Where(type => !type.IsNested && !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false))
            .Where(type => type.Namespace is { } ns && (ns == features || ns.StartsWith(features + ".", StringComparison.Ordinal)))
            .Where(type => type.Namespace!.Split('.').Length != features.Split('.').Length + 1)
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Rangez chaque type d'un cas d'utilisation dans Features/<Cas>/.");
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Chaque_slice_expose_un_seul_endpoint_nomme_d_apres_elle(string module)
    {
        var problems = Solution.Module(module).GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IEndpoint)))
            .GroupBy(type => type.Namespace!)
            .SelectMany(group =>
            {
                var slice = group.Key.Split('.')[^1];
                return group.Count() != 1
                    ? [$"{group.Key} : {group.Count()} endpoints"]
                    : group.Where(type => type.Name != slice + "Endpoint").Select(type => $"{type.FullName} : attendu {slice}Endpoint");
            })
            .ToList();

        problems.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Chaque_message_porte_le_nom_de_sa_slice_et_a_un_seul_handler_a_cote(string module)
    {
        var assembly = Solution.Module(module);
        var handlers = Implementations(assembly, typeof(IRequestHandler<,>)).ToList();

        var problems = Messages(assembly)
            .SelectMany(message =>
            {
                var slice = message.Namespace!.Split('.')[^1];
                var found = handlers.Where(pair => pair.Target == message).Select(pair => pair.Type).ToList();
                var errors = new List<string>();
                if (message.Name != slice + "Command" && message.Name != slice + "Query")
                {
                    errors.Add($"{message.FullName} : attendu {slice}Command ou {slice}Query");
                }

                if (found.Count != 1 || found[0].Namespace != message.Namespace)
                {
                    errors.Add($"{message.FullName} : {found.Count} handler(s) dans sa slice");
                }

                return errors;
            })
            .ToList();

        problems.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Le_validateur_est_dans_la_slice_de_son_message(string module)
    {
        var offenders = Implementations(Solution.Module(module), typeof(IValidator<>))
            .Where(pair => pair.Type.Namespace != pair.Target.Namespace)
            .Select(pair => pair.Type.FullName)
            .ToList();

        offenders.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Les_endpoints_n_appellent_pas_les_handlers_directement(string module)
    {
        var offenders = Solution.Module(module).GetTypes()
            .Where(type => type.IsAssignableTo(typeof(IEndpoint)))
            .SelectMany(type => type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Append(type))
            .Where(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Any(parameter => parameter.ParameterType.IsGenericType
                    && parameter.ParameterType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Injectez ISender dans les endpoints : sans lui, le pipeline est contourné.");
    }

    private static List<string> SliceNamespaces(Assembly assembly) => assembly.GetTypes()
        .Where(type => !type.IsNested && type.IsClass && type.IsAssignableTo(typeof(IEndpoint)))
        .Select(type => type.Namespace!)
        .Distinct()
        .ToList();

    private static IEnumerable<Type> Messages(Assembly assembly) => assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false })
        .Where(type => type.GetInterfaces().Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>)));

    private static IEnumerable<(Type Type, Type Target)> Implementations(Assembly assembly, Type openContract) => assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
        .SelectMany(type => type.GetInterfaces()
            .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == openContract)
            .Select(contract => (type, contract.GetGenericArguments()[0])));
}
