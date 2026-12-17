namespace RoadtripPlanner.Api.Exception;

public sealed class InvalidUserHeaderException() : global::System.Exception("Exactly one valid X-User-ID header is required.") { }
