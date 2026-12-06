# Distributed Trip Booking

Week 03: RabbitMQ publishing and consumer logging.
1. Install .NET 10 and Docker.
2. Run `docker compose up -d` then `dotnet build`.
3. Run `dotnet run --project src/Trip.Api` and `dotnet run --project src/Matching.Worker` in separate terminals.
4. POST http://localhost:8087/trips with JSON {"userId":1,"pickupLocation":"ICTU","destination":"Thai Nguyen"}.
5. Inspect worker logs and RabbitMQ Management at http://localhost:15673 (trip / trip_dev, local development only).
The week 3 worker acknowledges messages and logs them; actual driver matching starts in week 4. Existing Requested trips will need to be recovered in the next stage. Runtime tests pending.
