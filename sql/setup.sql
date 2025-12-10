-- SQL Server setup script for Order Ingestion Microservice
SET NOCOUNT ON;

IF OBJECT_ID('dbo.OrderItemType', 'TT') IS NOT NULL
    DROP TYPE dbo.OrderItemType;
GO
CREATE TYPE dbo.OrderItemType AS TABLE(
    SKU NVARCHAR(100),
    Name NVARCHAR(200),
    Quantity INT,
    UnitPrice DECIMAL(18,4)
);
GO

IF OBJECT_ID('dbo.Customers') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID('dbo.Orders') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.Customers') IS NOT NULL DROP TABLE dbo.Customers;
GO

CREATE TABLE dbo.Customers (
    CustomerId INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Email NVARCHAR(320) NOT NULL UNIQUE,
    Phone NVARCHAR(50) NULL,
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.Orders (
    OrderId INT IDENTITY PRIMARY KEY,
    CustomerId INT NOT NULL FOREIGN KEY REFERENCES dbo.Customers(CustomerId),
    TotalAmount DECIMAL(18,4) NOT NULL,
    RequestId NVARCHAR(100) NULL UNIQUE, -- used for idempotency
    CreatedAt DATETIME2 DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.OrderItems (
    OrderItemId INT IDENTITY PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
    SKU NVARCHAR(100) NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,4) NOT NULL,
    LineTotal AS (Quantity * UnitPrice) PERSISTED
);
GO

-- Stored procedure that inserts customer (if not exists), orders and items idempotently based on RequestId
IF OBJECT_ID('dbo.sp_InsertOrder', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_InsertOrder;
GO
CREATE PROCEDURE dbo.sp_InsertOrder
    @RequestId NVARCHAR(100),
    @CustomerName NVARCHAR(200),
    @CustomerEmail NVARCHAR(320),
    @CustomerPhone NVARCHAR(50) = NULL,
    @Items dbo.OrderItemType READONLY,
    @OutOrderId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        -- Check for existing order by RequestId (idempotency)
        IF @RequestId IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.Orders WHERE RequestId = @RequestId)
        BEGIN
            SELECT @OutOrderId = OrderId FROM dbo.Orders WHERE RequestId = @RequestId;
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- Insert or get customer
        DECLARE @CustomerId INT;
        SELECT @CustomerId = CustomerId FROM dbo.Customers WHERE Email = @CustomerEmail;
        IF @CustomerId IS NULL
        BEGIN
            INSERT INTO dbo.Customers (Name, Email, Phone)
            VALUES (@CustomerName, @CustomerEmail, @CustomerPhone);
            SET @CustomerId = SCOPE_IDENTITY();
        END

        -- Compute total amount
        DECLARE @Total DECIMAL(18,4) = 0;
        SELECT @Total = SUM(ISNULL(Quantity,0) * ISNULL(UnitPrice,0)) FROM @Items;
        IF @Total IS NULL SET @Total = 0;

        -- Insert order
        INSERT INTO dbo.Orders (CustomerId, TotalAmount, RequestId)
        VALUES (@CustomerId, @Total, @RequestId);
        SET @OutOrderId = SCOPE_IDENTITY();

        -- Insert items
        INSERT INTO dbo.OrderItems (OrderId, SKU, Name, Quantity, UnitPrice)
        SELECT @OutOrderId, SKU, Name, Quantity, UnitPrice FROM @Items;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
        RAISERROR('sp_InsertOrder failed: %s', 16, 1, @ErrMsg);
    END CATCH
END
GO