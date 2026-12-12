using System.Reflection;
using Lab.ArchitectureTests.Helpers;
using Microsoft.EntityFrameworkCore;
using NetArchTest.Rules;

namespace Lab.ArchitectureTests.Modules;

// Les frontières du monolithe modulaire, vérifiées à chaque build :
// - un module ne connaît des autres modules que leurs Contracts ;
// - les Contracts ne dépendent de rien ;
// - un module n'expose que sa classe <Nom>Module, tout le reste est internal ;
// - chaque module a son propre schéma de base de données.
public sealed class ModuleBoundaryTests
{
    [Fact]
    public void La_solution_contient_au_moins_deux_modules()
    {
        Solution.Modules.Count.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Un_module_ne_reference_que_les_Contracts_des_autres_modules(string module)
    {
        var offenders = Solution.Module(module).GetReferencedAssemblies()
            .Where(name => name.Name!.StartsWith(Solution.ModulesPrefix, StringComparison.Ordinal) && !Solution.IsContracts(name))
            .Select(name => name.Name)
            .ToList();

        offenders.ShouldBeEmpty("Passez par le projet <Module>.Contracts de l'autre module, jamais par son implémentation.");
    }

    [Fact]
    public void Les_Contracts_ne_dependent_d_aucun_projet_de_la_solution()
    {
        var offenders = Solution.Contracts
            .SelectMany(contracts => contracts.GetReferencedAssemblies()
                .Where(name => name.Name!.StartsWith(Solution.Root + ".", StringComparison.Ordinal))
                .Select(name => $"{contracts.GetName().Name} -> {name.Name}"))
            .ToList();

        offenders.ShouldBeEmpty("Un projet Contracts ne contient que des interfaces et des DTO, sans dépendance.");
    }

    [Fact]
    public void Le_noyau_partage_ne_depend_d_aucun_module()
    {
        var offenders = Solution.Shared.GetReferencedAssemblies()
            .Where(name => name.Name!.StartsWith(Solution.ModulesPrefix, StringComparison.Ordinal))
            .Select(name => name.Name)
            .ToList();

        offenders.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Un_module_n_expose_que_sa_classe_Module(string module)
    {
        var publicTypes = Solution.Module(module).GetExportedTypes().Select(type => type.Name).ToList();

        publicTypes.ShouldBe([$"{module}Module"], "Rendez internal tout type du module autre que son point d'entrée.");
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Le_domaine_d_un_module_ne_depend_ni_d_EF_Core_ni_d_ASP_NET_Core(string module)
    {
        var assembly = Solution.Module(module);
        var result = Types.InAssembly(assembly)
            .That().ResideInNamespace($"{assembly.GetName().Name}.Domain")
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "FluentValidation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(result.FailingTypesMessage());
    }

    [Theory]
    [MemberData(nameof(Solution.ModuleNames), MemberType = typeof(Solution))]
    public void Chaque_module_a_un_seul_DbContext_dans_son_propre_schema(string module)
    {
        var assembly = Solution.Module(module);
        var contexts = assembly.GetTypes().Where(type => type.IsAssignableTo(typeof(DbContext)) && !type.IsAbstract).ToList();
        contexts.Count.ShouldBe(1, $"Le module {module} doit avoir exactement un DbContext.");

        var expected = (string)assembly.GetType($"{assembly.GetName().Name}.{module}Module")!
            .GetField("Schema", BindingFlags.Public | BindingFlags.Static)!
            .GetValue(null)!;

        SchemaOf(contexts[0]).ShouldBe(expected);
    }

    [Fact]
    public void Deux_modules_n_ont_jamais_le_meme_schema()
    {
        var schemas = Solution.Modules
            .SelectMany(module => module.GetTypes().Where(type => type.IsAssignableTo(typeof(DbContext)) && !type.IsAbstract))
            .Select(SchemaOf)
            .ToList();

        schemas.ShouldBeUnique();
    }

    // Construit le modèle EF Core sans se connecter à la base, pour lire son schéma par défaut.
    private static string? SchemaOf(Type contextType)
    {
        var builder = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(contextType))!;
        builder.UseNpgsql("Host=localhost");
        using var context = (DbContext)Activator.CreateInstance(contextType, builder.Options)!;
        return context.Model.GetDefaultSchema();
    }
}
