namespace Trip.Shared;
public record MatchRequest(int TripId);
public static class TripMessages { public const string Queue="trip.match.requests"; }