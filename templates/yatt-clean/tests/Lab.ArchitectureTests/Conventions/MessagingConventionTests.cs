using System.Reflection;
using Lab.Application.Messaging.Interfaces;

namespace Lab.ArchitectureTests.Conventions;

// Règles du médiateur :
// - chaque commande ou requête (IRequest<>) a exactement un handler ;
// - les endpoints passent par ISender, jamais directement par un handler.
public sealed class MessagingConventionTests
{
    private static readonly Assembly Application = typeof(Lab.Application.DependencyInjection).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void Chaque_message_a_exactement_un_handler()
    {
        var handled = Application.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces())
            .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
            .Select(contract => contract.GetGenericArguments()[0])
            .ToList();

        var problems = Application.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => type.GetInterfaces().Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .Select(message => (message, count: handled.Count(type => type == message)))
            .Where(entry => entry.count != 1)
            .Select(entry => $"{entry.message.FullName} : {entry.count} handler(s)")
            .ToList();

        problems.ShouldBeEmpty("Chaque commande ou requête doit avoir un, et un seul, handler, rangé dans le même dossier qu'elle.");
    }

    [Fact]
    public void Les_endpoints_n_appellent_pas_les_handlers_directement()
    {
        var offenders = Api.GetTypes()
            .Where(type => type.Namespace?.EndsWith(".Endpoints", StringComparison.Ordinal) == true)
            .SelectMany(type => type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Append(type))
            .Where(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Any(parameter => parameter.ParameterType.IsGenericType
                    && parameter.ParameterType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Injectez ISender dans les endpoints : sans lui, le pipeline (journalisation...) est contourné.");
    }
}
