using System.Reflection;
using System.Text.RegularExpressions;
using Lab.Api.Common.Endpoints;
using Lab.ArchitectureTests.Helpers;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Slices;

// La règle centrale de la Vertical Slice Architecture : une slice est un cas d'utilisation complet,
// rangé dans Features/<Feature>/<Cas>/, et elle ne dépend d'aucune autre slice.
// Ce qui doit être partagé descend dans Domain/ (règles métier) ou Common/ (technique).
public sealed class SliceIsolationTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;

    // Calculés plutôt qu'écrits en dur : le nom « Lab » est remplacé quand on crée un projet avec le template.
    private static readonly string RootNamespace = typeof(IEndpoint).Namespace![..typeof(IEndpoint).Namespace!.IndexOf(".Common", StringComparison.Ordinal)];
    private static readonly string FeaturesNamespace = $"{RootNamespace}.Features";

    public static TheoryData<string> Slices()
    {
        var data = new TheoryData<string>();
        foreach (var slice in SliceNamespaces())
        {
            data.Add(slice);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Slices))]
    public void Une_slice_ne_depend_d_aucune_autre_slice(string slice)
    {
        // On compare des noms complets de types, pas des namespaces : une slice CreateItem
        // ne doit pas être confondue avec une slice CreateItemBatch.
        var otherSliceTypes = Api.GetTypes()
            .Where(type => !type.IsNested && type.Namespace != slice && SliceNamespaces().Contains(type.Namespace))
            .Select(type => type.FullName!)
            .ToArray();
        if (otherSliceTypes.Length == 0)
        {
            return;
        }

        var result = Types.InAssembly(Api)
            .That().ResideInNamespaceMatching($"^{Regex.Escape(slice)}$")
            .ShouldNot().HaveDependencyOnAny(otherSliceTypes)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Tous_les_types_de_Features_sont_dans_une_slice()
    {
        var offenders = Api.GetTypes()
            .Where(type => !type.IsNested && IsCompilerGenerated(type) is false)
            .Where(type => type.Namespace is { } ns && (ns == FeaturesNamespace || ns.StartsWith(FeaturesNamespace + ".", StringComparison.Ordinal)))
            .Where(type => type.Namespace!.Split('.').Length != FeaturesNamespace.Split('.').Length + 2)
            .Select(type => type.FullName)
            .ToList();

        offenders.ShouldBeEmpty("Rangez chaque type d'un cas d'utilisation dans Features/<Feature>/<Cas>/.");
    }

    [Fact]
    public void Common_et_Domain_ne_dependent_pas_des_slices()
    {
        var result = Types.InAssembly(Api)
            .That().ResideInNamespace($"{RootNamespace}.Common")
            .Or().ResideInNamespace($"{RootNamespace}.Domain")
            .ShouldNot().HaveDependencyOn(FeaturesNamespace)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Fact]
    public void Le_domaine_ne_depend_ni_d_EF_Core_ni_d_ASP_NET_Core_ni_de_la_persistance()
    {
        var result = Types.InAssembly(Api)
            .That().ResideInNamespace($"{RootNamespace}.Domain")
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "FluentValidation",
                $"{RootNamespace}.Common.Persistence",
                $"{RootNamespace}.Common.Messaging",
                $"{RootNamespace}.Common.Endpoints")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    internal static IReadOnlyList<string> SliceNamespaces() => Api.GetTypes()
        .Where(type => !type.IsNested && type.IsAssignableTo(typeof(IEndpoint)) && type.IsClass)
        .Select(type => type.Namespace!)
        .Where(ns => ns.StartsWith(FeaturesNamespace + ".", StringComparison.Ordinal))
        .Distinct()
        .Order(StringComparer.Ordinal)
        .ToList();

    private static bool IsCompilerGenerated(Type type) =>
        type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false);
}
