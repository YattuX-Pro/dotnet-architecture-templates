using System.Reflection;
using Lab.Shared.Messaging;

namespace Lab.ArchitectureTests.Helpers;

/// <summary>
/// Les assemblies de la solution, retrouvées à partir de l'hôte. Les noms sont calculés, jamais écrits en dur :
/// le préfixe « Lab » est remplacé quand on crée un projet avec le template.
/// </summary>
internal static class Solution
{
    public static readonly Assembly Host = typeof(Program).Assembly;

    public static readonly Assembly Shared = typeof(ISender).Assembly;

    /// <summary>Préfixe commun des projets, par exemple « Lab ».</summary>
    public static readonly string Root = Host.GetName().Name![..Host.GetName().Name!.LastIndexOf('.')];

    public static readonly string ModulesPrefix = $"{Root}.Modules.";

    /// <summary>Les modules, c'est-à-dire les projets <c>&lt;Root&gt;.Modules.&lt;Nom&gt;</c> référencés par l'hôte.</summary>
    public static IReadOnlyList<Assembly> Modules { get; } = Host.GetReferencedAssemblies()
        .Where(name => name.Name!.StartsWith(ModulesPrefix, StringComparison.Ordinal) && !IsContracts(name))
        .Select(Assembly.Load)
        .OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal)
        .ToList();

    /// <summary>Les projets de contrats, référencés par au moins un module.</summary>
    public static IReadOnlyList<Assembly> Contracts { get; } = Modules
        .SelectMany(module => module.GetReferencedAssemblies())
        .Where(IsContracts)
        .Select(name => name.Name!)
        .Distinct()
        .Select(name => Assembly.Load(name))
        .ToList();

    public static string ModuleName(Assembly module) => module.GetName().Name![ModulesPrefix.Length..];

    public static bool IsContracts(AssemblyName name) =>
        name.Name!.StartsWith(ModulesPrefix, StringComparison.Ordinal) && name.Name.EndsWith(".Contracts", StringComparison.Ordinal);

    public static TheoryData<string> ModuleNames()
    {
        var data = new TheoryData<string>();
        foreach (var module in Modules)
        {
            data.Add(ModuleName(module));
        }

        return data;
    }

    public static Assembly Module(string name) => Modules.Single(module => ModuleName(module) == name);
}
