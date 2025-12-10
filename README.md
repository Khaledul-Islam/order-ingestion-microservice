
# Order Ingestion Microservice (Part 1)

This deliverable implements **Part 1: Core Backend Challenge (API & Database)** from the technical assessment.

## What’s included
- ASP.NET Core Web API (C#) using Dapper for efficient DB access.
- SQL script (`sql/setup.sql`) to create tables, types and a stored procedure `sp_InsertOrder` that handles idempotent inserts using `RequestId` and a TVP for items.
- Background mock Logistics call simulated asynchronously to avoid blocking the API.

## How to run locally (Windows / Linux / Docker)
1. Ensure you have .NET 8 SDK installed.
2. Create a SQL Server instance and run `sql/setup.sql` to create schema and stored procedure.
3. Update the connection string in `appsettings.json` or set `ConnectionStrings__Default` environment variable.
4. From the `src/OrderIngestion` folder run:
   ```bash
   dotnet run
   ```
5. POST `http://localhost:5000/api/v1/orders` with a JSON body (example in `examples/order.json`) and header `Idempotency-Key` (a GUID or unique string).

## Validation error codes
- `ERR_INVALID_PAYLOAD` - payload missing or malformed
- `ERR_INVALID_CUSTOMER_EMAIL` - invalid customer email
- `ERR_INVALID_ITEM` - item validation failed (quantity/price)
- `ERR_MISSING_IDEMPOTENCY_KEY` - missing idempotency header

## Files included
- `src/OrderIngestion/` — ASP.NET Core project source
- `sql/setup.sql` — SQL schema and stored procedure
- `examples/order.json` — sample payload

