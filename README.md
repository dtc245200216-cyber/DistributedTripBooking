# Distributed Trip Booking

Week 02: REST API. Install .NET 10 and Docker. Run `docker compose up -d db`, `dotnet build`, `dotnet run --project src/Trip.Api`. API at http://localhost:8087. POST /trips with {"userId":1,"pickupLocation":"ICTU","destination":"Thai Nguyen"}; GET /trips/1; GET /users/1/trips; GET /drivers/available; PATCH /trips/1/status with {"status":"Cancelled"}. Matching comes later. Runtime tests pending.
