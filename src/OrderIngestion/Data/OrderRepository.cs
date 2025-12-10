using Dapper;
using OrderIngestion.Models;
using System.Data;

namespace OrderIngestion.Data;

public class OrderRepository(IDbConnection db) : IOrderRepository
{
    public async Task<int> InsertOrderAsync(string requestId, OrderRequest req)
    {
        if (req.Customer == null) throw new ArgumentException("Customer required");
        if (req.Items == null || !req.Items.Any()) throw new ArgumentException("Items required");

        // Use a DataTable to send as TVP
        var table = new DataTable();
        table.Columns.Add("SKU", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Quantity", typeof(int));
        table.Columns.Add("UnitPrice", typeof(decimal));
        foreach (var it in req.Items)
        {
            var row = table.NewRow();
            row["SKU"] = it.SKU ?? "";
            row["Name"] = it.Name ?? "";
            row["Quantity"] = it.Quantity;
            row["UnitPrice"] = it.UnitPrice;
            table.Rows.Add(row);
        }

        var parameters = new DynamicParameters();
        parameters.Add("@RequestId", requestId);
        parameters.Add("@CustomerName", req.Customer.Name);
        parameters.Add("@CustomerEmail", req.Customer.Email);
        parameters.Add("@CustomerPhone", req.Customer.Phone);
        parameters.Add("@Items", table.AsTableValuedParameter("dbo.OrderItemType"));
        parameters.Add("@OutOrderId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        db.Open();
        try
        {
            await db.ExecuteAsync("dbo.sp_InsertOrder", parameters, commandType: CommandType.StoredProcedure);
            var outId = parameters.Get<int>("@OutOrderId");
            return outId;
        }
        finally
        {
            db.Close();
        }
    }
}