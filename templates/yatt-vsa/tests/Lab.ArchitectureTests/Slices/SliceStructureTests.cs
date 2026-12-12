using System.Reflection;
using FluentValidation;
using Lab.Api.Common.Endpoints;
using Lab.Api.Common.Messaging;

namespace Lab.ArchitectureTests.Slices;

// Ce que contient une slice Features/<Feature>/<Cas>/ :
// - <Cas>Endpoint : la route HTTP (IEndpoint), qui passe par ISender ;
// - <Cas>Command ou <Cas>Query : le message, avec un et un seul handler <Cas>Handler à côté de lui ;
// - <Cas>Validator (facultatif), <Cas>Response.
public sealed class SliceStructureTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void Chaque_slice_expose_un_seul_endpoint_nomme_d_apres_elle()
    {
        var problems = Api.GetTypes()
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

    [Fact]
    public void Chaque_message_porte_le_nom_de_sa_slice()
    {
        var offenders = Messages()
            .Where(message =>
            {
                var slice = message.Namespace!.Split('.')[^1];
                return message.Name != slice + "Command" && message.Name != slice + "Query";
            })
            .Select(message => message.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Nommez le message de la slice <Cas> : <Cas>Command (modifie) ou <Cas>Query (lit).");
    }

    [Fact]
    public void Chaque_message_a_exactement_un_handler_dans_sa_slice()
    {
        var handlers = Implementations(typeof(IRequestHandler<,>)).ToList();

        var problems = Messages()
            .Select(message => (message, found: handlers.Where(pair => pair.Target == message).Select(pair => pair.Type).ToList()))
            .Where(entry => entry.found.Count != 1 || entry.found[0].Namespace != entry.message.Namespace)
            .Select(entry => $"{entry.message.FullName} : {entry.found.Count} handler(s)")
            .ToList();

        problems.ShouldBeEmpty("Chaque commande ou requête doit avoir un, et un seul, handler, dans le même dossier qu'elle.");
    }

    [Fact]
    public void Le_validateur_est_dans_la_slice_de_son_message()
    {
        var offenders = Implementations(typeof(IValidator<>))
            .Where(pair => pair.Type.Namespace != pair.Target.Namespace)
            .Select(pair => pair.Type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Placez chaque validateur dans la slice de la commande ou de la requête qu'il valide.");
    }

    [Fact]
    public void Les_endpoints_n_appellent_pas_les_handlers_directement()
    {
        var offenders = Api.GetTypes()
            .Where(type => type.IsAssignableTo(typeof(IEndpoint)))
            .SelectMany(type => type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Append(type))
            .Where(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Any(parameter => parameter.ParameterType.IsGenericType
                    && parameter.ParameterType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Injectez ISender dans les endpoints : sans lui, le pipeline (journalisation, validation) est contourné.");
    }

    private static IEnumerable<Type> Messages() => Api.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false })
        .Where(type => type.GetInterfaces().Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>)));

    private static IEnumerable<(Type Type, Type Target)> Implementations(Type openContract) => Api.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
        .SelectMany(type => type.GetInterfaces()
            .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == openContract)
            .Select(contract => (type, contract.GetGenericArguments()[0])));
}
