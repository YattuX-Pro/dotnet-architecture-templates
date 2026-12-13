namespace Lab.Application.Authentication.Models;

/// <summary>
/// Résultat d'une création de compte. Un échec attendu (adresse déjà prise, mot de passe trop faible) n'est pas
/// une exception côté Identity : c'est le cas d'utilisation qui décide de la réponse (409 ou 400).
/// </summary>
public sealed record RegistrationResult
{
    private RegistrationResult(AuthenticatedUser? user, bool emailAlreadyUsed, IReadOnlyList<string> passwordErrors)
    {
        User = user;
        EmailAlreadyUsed = emailAlreadyUsed;
        PasswordErrors = passwordErrors;
    }

    /// <summary>Le compte créé, ou null en cas d'échec.</summary>
    public AuthenticatedUser? User { get; }

    public bool EmailAlreadyUsed { get; }

    /// <summary>Les règles de mot de passe non respectées (longueur, chiffre, majuscule…).</summary>
    public IReadOnlyList<string> PasswordErrors { get; }

    public static RegistrationResult Success(AuthenticatedUser user) => new(user, false, []);

    public static RegistrationResult DuplicateEmail() => new(null, true, []);

    public static RegistrationResult InvalidPassword(IReadOnlyList<string> errors) => new(null, false, errors);
}
