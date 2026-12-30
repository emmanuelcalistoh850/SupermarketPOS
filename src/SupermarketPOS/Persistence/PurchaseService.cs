using System;
using System.Globalization;
namespace SupermarketPOS.Persistence
{
    internal sealed class PurchaseService
    {
        private readonly PosDatabase db;
        internal PurchaseService(PosDatabase db) { this.db=db; }
        internal void Receive(long user,long product,string supplier,string reference,long quantityMilli,long costMinor)
        {
            if(string.IsNullOrWhiteSpace(supplier)||string.IsNullOrWhiteSpace(reference)||quantityMilli<=0||costMinor<0)
                throw new ArgumentException("Supplier, reference, positive quantity and non-negative unit cost required.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1 AND role='admin';";
                cmd.Parameters.AddWithValue("$u",user);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Administrator required.");
                cmd.Parameters.AddWithValue("$p",product);
                cmd.CommandText="SELECT count(*) FROM products WHERE id=$p AND active=1;";
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Active product required.");
                cmd.Parameters.AddWithValue("$s",supplier.Trim());
                cmd.CommandText="SELECT id FROM suppliers WHERE name=$s AND active=1 LIMIT 1;";
                object id=cmd.ExecuteScalar();
                if(id==null) { cmd.CommandText="INSERT INTO suppliers(name) VALUES($s);"; cmd.ExecuteNonQuery(); cmd.CommandText="SELECT last_insert_rowid();"; id=cmd.ExecuteScalar(); }
                cmd.Parameters.AddWithValue("$sid",id);
                cmd.Parameters.AddWithValue("$ref",reference.Trim());
                cmd.CommandText="SELECT count(*) FROM purchases WHERE supplier_id=$sid AND reference=$ref;";
                if(Convert.ToInt32(cmd.ExecuteScalar())!=0) throw new InvalidOperationException("Supplier reference already received.");
                cmd.Parameters.AddWithValue("$t",DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture));
                cmd.CommandText="INSERT INTO purchases(supplier_id,reference,created_utc,user_id) VALUES($sid,$ref,$t,$u);";
                cmd.ExecuteNonQuery(); cmd.CommandText="SELECT last_insert_rowid();"; long purchase=Convert.ToInt64(cmd.ExecuteScalar());
                cmd.Parameters.AddWithValue("$id",purchase); cmd.Parameters.AddWithValue("$q",quantityMilli); cmd.Parameters.AddWithValue("$cost",costMinor);
                cmd.CommandText="INSERT INTO purchase_lines(purchase_id,product_id,qty_milli,unit_cost_minor) VALUES($id,$p,$q,$cost);"; cmd.ExecuteNonQuery();
                cmd.CommandText="INSERT INTO stock_movements(product_id,qty_milli,kind,reference_id,user_id,created_utc) VALUES($p,$q,'purchase',$id,$u,$t);"; cmd.ExecuteNonQuery();
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'receive','purchase',$id,$t,$ref);"; cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }
    }
}
