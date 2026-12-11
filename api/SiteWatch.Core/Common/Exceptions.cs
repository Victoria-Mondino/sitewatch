namespace SiteWatch.Core.Common;

/// <summary>Thrown when a requested resource does not exist (mapped to HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>Thrown on business rule violations (mapped to HTTP 400).</summary>
public class DomainValidationException(string message) : Exception(message);
