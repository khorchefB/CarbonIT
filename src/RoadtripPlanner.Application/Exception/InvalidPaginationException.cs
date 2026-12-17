namespace RoadtripPlanner.Application.Exception;

public sealed class InvalidPaginationException()
    : global::System.Exception("Page must be positive and pageSize must be between 1 and 100.") { }
