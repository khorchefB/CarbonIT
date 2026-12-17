namespace RoadtripPlanner.Application.Exception;

public sealed class RoadtripConcurrencyException()
    : global::System.Exception("The roadtrip was modified by another request. Reload it and retry.") { }
