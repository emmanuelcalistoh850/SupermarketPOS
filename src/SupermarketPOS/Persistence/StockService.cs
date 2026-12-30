using System;
using System.Globalization;

namespace SupermarketPOS.Persistence
{
    internal sealed class StockService
    {
        private readonly PosDatabase db;
        internal StockService(PosDatabase db) { this.db=db; }

        // Caller must supply the authenticated administrator's user ID.
        internal void Adjust(long productId,long userId,long quantityMilli,string reason)
        {
            if(quantityMilli==0 || string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("A non-zero quantity and reason are required.");
            using(var c=db.Open())
            using(var tx=c.BeginTransaction())
            using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1 AND role='admin';";
                cmd.Parameters.AddWithValue("$u",userId);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Active administrator required.");
                cmd.CommandText="SELECT coalesce(sum(qty_milli),0) FROM stock_movements WHERE product_id=$p;";
                cmd.Parameters.AddWithValue("$p",productId);
                long current=Convert.ToInt64(cmd.ExecuteScalar());
                if(checked(current+quantityMilli)<0) throw new InvalidOperationException("Adjustment would create negative stock.");
                string now=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                cmd.CommandText=@"INSERT INTO stock_movements(product_id,qty_milli,kind,user_id,created_utc)
VALUES($p,$q,'adjustment',$u,$t);";
                cmd.Parameters.AddWithValue("$q",quantityMilli);
                cmd.Parameters.AddWithValue("$t",now);
                cmd.ExecuteNonQuery();
                cmd.CommandText=@"INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details)
VALUES($u,'adjust','product',$p,$t,$reason);";
                cmd.Parameters.AddWithValue("$reason",reason.Trim());
                cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }
    }
}
