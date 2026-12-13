namespace Lab.Application.Authentication.Models;

/// <summary>Un jeton d'accès et sa date d'expiration.</summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
