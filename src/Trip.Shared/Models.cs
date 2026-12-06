namespace Trip.Shared;
public enum TripStatus { Requested, Matched, InProgress, Completed, Cancelled }
public class Passenger { public int Id {get;set;} public string FullName {get;set;} = ""; }
public class Driver { public int Id {get;set;} public string FullName {get;set;} = ""; public bool IsAvailable {get;set;} = true; }
public class Trip { public int Id {get;set;} public int UserId {get;set;} public int? DriverId {get;set;} public string PickupLocation {get;set;} = ""; public string Destination {get;set;} = ""; public TripStatus Status {get;set;} public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public DateTime UpdatedAt {get;set;} = DateTime.UtcNow; }