namespace SiteIssues.Domain;

/// <summary>
/// Thrown when closing an issue nobody has fixed.
/// The API turns this into an HTTP 422 response.
/// </summary>
public sealed class DomainRuleException(string message) : Exception(message);