using System;
namespace SupermarketPOS.Persistence
{
    internal sealed class CheckoutSettings
    {
        private readonly PosDatabase db;
        internal CheckoutSettings(PosDatabase db) { this.db=db; }
        internal int Rate(string key)
        {
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT value FROM settings WHERE key=$k;"; cmd.Parameters.AddWithValue("$k",key);
                object v=cmd.ExecuteScalar(); return v==null?0:int.Parse(Convert.ToString(v));
            }
        }
        internal void Save(long admin,int discount,int tax)
        {
            if(discount<0||discount>10000||tax<0||tax>10000) throw new ArgumentException("Rates must be 0–100%.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx; cmd.Parameters.AddWithValue("$u",admin);
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND role='admin' AND active=1;";
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Admin required.");
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$d",discount.ToString()); cmd.Parameters.AddWithValue("$t",tax.ToString());
                cmd.CommandText="INSERT OR REPLACE INTO settings(key,value) VALUES('discount_bps',$d),('tax_bps',$t);"; cmd.ExecuteNonQuery();
                cmd.Parameters.AddWithValue("$u",admin); cmd.Parameters.AddWithValue("$now",DateTime.UtcNow.ToString("o"));
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,created_utc,details) VALUES($u,'update','checkout_settings',$now,'discount_bps='||$d||';tax_bps='||$t);";
                cmd.ExecuteNonQuery(); tx.Commit();
            }
        }
    }
}
