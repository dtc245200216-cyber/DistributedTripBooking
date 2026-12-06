using Microsoft.EntityFrameworkCore;
namespace Trip.Shared;
public class TripDb(DbContextOptions<TripDb> options): DbContext(options) {
 public DbSet<Passenger> Passengers => Set<Passenger>();
 public DbSet<Driver> Drivers => Set<Driver>();
 public DbSet<Trip> Trips => Set<Trip>();
 protected override void OnModelCreating(ModelBuilder b) {
 b.Entity<Trip>().HasOne<Passenger>().WithMany().HasForeignKey(t=>t.UserId);
 b.Entity<Trip>().HasOne<Driver>().WithMany().HasForeignKey(t=>t.DriverId);
 b.Entity<Passenger>().HasData(new Passenger{Id=1,FullName="Nguyen Van An"},new Passenger{Id=2,FullName="Tran Thi Mai"});
 b.Entity<Driver>().HasData(new Driver{Id=1,FullName="Driver 1"},new Driver{Id=2,FullName="Driver 2"});
 }
}