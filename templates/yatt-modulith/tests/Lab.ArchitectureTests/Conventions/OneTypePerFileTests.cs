using System.Text.RegularExpressions;

namespace Lab.ArchitectureTests.Conventions;

// Un type par fichier, et le fichier porte le nom du type, partout : dans une slice aussi.
// Une slice CQRS Features/<Cas>/ d'un module contient donc un fichier par rôle :
// <Cas>Command.cs ou <Cas>Query.cs, <Cas>Response.cs (ou un autre DTO), <Cas>Validator.cs, <Cas>Handler.cs, <Cas>Endpoint.cs.
// La réflexion ne voit pas les fichiers : ce test lit donc les sources.
public sealed partial class OneTypePerFileTests
{
    // Une déclaration de premier niveau commence en colonne 0 (namespaces de portée fichier) :
    // modificateurs éventuels, puis class, record, record struct, struct, interface ou enum, puis le nom.
    [GeneratedRegex(@"^(?:[a-z]+\s+)*?(?:record\s+(?:struct|class)|class|record|struct|interface|enum)\s+(?<name>\w+)")]
    private static partial Regex TopLevelType();

    // Les migrations EF Core sont générées par paires (Migration + Designer) : elles échappent à la règle.
    private static readonly string[] IgnoredFolders = ["bin", "obj", "Migrations"];

    public static TheoryData<string> SourceFolders() => ["src", "tests"];

    [Theory]
    [MemberData(nameof(SourceFolders))]
    public void Chaque_fichier_contient_un_seul_type_qui_porte_son_nom(string folder)
    {
        var root = Path.Combine(SolutionDirectory(), folder);

        var problems = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar).Any(IgnoredFolders.Contains))
            .Select(file => (file, types: File.ReadLines(file)
                .Select(line => TopLevelType().Match(line))
                .Where(match => match.Success)
                .Select(match => match.Groups["name"].Value)
                .ToList()))
            .Where(entry => entry.types.Count != 1 || entry.types[0] != Path.GetFileNameWithoutExtension(entry.file))
            .Select(entry => $"{Path.GetRelativePath(root, entry.file)} : [{string.Join(", ", entry.types)}]")
            .ToList();

        problems.ShouldBeEmpty("Un type par fichier, nommé comme le type : séparez la commande, la réponse, le validateur, le handler et l'endpoint.");
    }

    // Le dossier de la solution est celui qui contient le fichier .slnx (son nom change avec le template).
    private static string SolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && directory.EnumerateFiles("*.slnx").Any() is false)
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Fichier .slnx introuvable au-dessus de " + AppContext.BaseDirectory);
    }
}
