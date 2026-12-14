namespace Trip.Shared;
public record MatchRequest(int TripId);
public static class TripMessages { public const string Queue="trip.match.requests"; }
public record TripStatusChanged(Guid EventId,int TripId,int UserId,int? DriverId,TripStatus? PreviousStatus,TripStatus Status,DateTime OccurredAt);
public static class TripLifecycle {
 public static bool CanTransition(TripStatus from,TripStatus to) => (from,to) is
 (TripStatus.Requested,TripStatus.Cancelled) or
 (TripStatus.Matched,TripStatus.Cancelled) or
 (TripStatus.Matched,TripStatus.InProgress) or
 (TripStatus.InProgress,TripStatus.Completed);
 public static bool ReleasesDriver(TripStatus status)=>status is TripStatus.Completed or TripStatus.Cancelled;
 public static TripStatusChanged Event(Trip trip,TripStatus? previous)=>new(Guid.NewGuid(),trip.Id,trip.UserId,trip.DriverId,previous,trip.Status,trip.UpdatedAt);
}
