namespace Trip.Shared;
public record CreateTrip(int UserId,string PickupLocation,string Destination);
public record UpdateStatus(TripStatus? Status);
