using Lab.Application;
using Lab.Domain.Exceptions;
using Mapster;

namespace Lab.UnitTests.Application.Mappings;

// On n'écrit aucune configuration Mapster par feature : Mapster associe les propriétés qui portent
// le même nom. Le risque : une propriété de la réponse sans équivalent dans l'entité partirait vide,
// sans erreur. Ce test l'empêche, sans configuration : pour chaque réponse de Features/<Feature>,
// il vérifie que l'entité de Domain/<Feature>/Entities fournit bien toutes ses propriétés.
public sealed class MappingConventionTests
{
    private const string FeaturesNs = "Lab.Application.Features.";

    public static TheoryData<Type, Type> EntityToResponsePairs()
    {
        var entities = typeof(DomainException).Assembly.GetTypes()
            .Where(type => type.Namespace?.EndsWith(".Entities", StringComparison.Ordinal) == true)
            .ToList();

        var pairs = new TheoryData<Type, Type>();
        var responses = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("Response", StringComparison.Ordinal)
                && type.Namespace?.StartsWith(FeaturesNs, StringComparison.Ordinal) == true);

        foreach (var response in responses)
        {
            var feature = response.Namespace![FeaturesNs.Length..].Split('.')[0];
            foreach (var entity in entities.Where(type => type.Namespace == $"Lab.Domain.{feature}.Entities"))
            {
                pairs.Add(entity, response);
            }
        }

        return pairs;
    }

    [Theory]
    [MemberData(nameof(EntityToResponsePairs))]
    public void Chaque_propriete_de_la_reponse_a_une_source_dans_l_entite(Type entity, Type response)
    {
        var config = new TypeAdapterConfig { RequireDestinationMemberSource = true };
        config.ForType(entity, response);

        Should.NotThrow(() => config.Compile());
    }
}
