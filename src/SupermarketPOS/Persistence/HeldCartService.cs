using System;
using System.Collections.Generic;
using System.Globalization;
namespace SupermarketPOS.Persistence
{
    internal sealed class HeldCartService
    {
        private readonly PosDatabase db;
        internal HeldCartService(PosDatabase db) { this.db=db; }
        internal void Hold(long user,IList<SaleItem> items)
        {
            if(items==null||items.Count==0) throw new ArgumentException("Cart empty.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx; cmd.Parameters.AddWithValue("$u",user);
                cmd.Parameters.AddWithValue("$t",DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture));
                cmd.CommandText="INSERT INTO held_carts(user_id,created_utc) SELECT $u,$t WHERE EXISTS(SELECT 1 FROM users WHERE id=$u AND active=1);";
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Inactive operator.");
                cmd.CommandText="SELECT last_insert_rowid();"; long id=Convert.ToInt64(cmd.ExecuteScalar());
                foreach(var x in items)
                {
                    if(x.Quantity<=0) throw new ArgumentException("Invalid quantity.");
                    cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$h",id); cmd.Parameters.AddWithValue("$p",x.ProductId);
                    cmd.Parameters.AddWithValue("$q",x.Quantity); cmd.Parameters.AddWithValue("$v",x.ExpectedPriceMinor);
                    cmd.CommandText="INSERT INTO held_lines(hold_id,product_id,quantity,price_minor) VALUES($h,$p,$q,$v);"; cmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
        }
        internal List<SaleItem> Resume(long user)
        {
            var list=new List<SaleItem>();
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx; cmd.Parameters.AddWithValue("$u",user);
                cmd.CommandText=@"SELECT l.product_id,l.quantity,l.price_minor,p.price_minor,p.active FROM held_lines l
                  JOIN held_carts h ON h.id=l.hold_id JOIN products p ON p.id=l.product_id WHERE h.user_id=$u;";
                using(var r=cmd.ExecuteReader()) while(r.Read())
                {
                    if(r.GetInt64(2)!=r.GetInt64(3)||r.GetInt32(4)!=1) throw new InvalidOperationException("Held product changed. Review before resuming.");
                    list.Add(new SaleItem { ProductId=r.GetInt64(0),Quantity=r.GetInt64(1),ExpectedPriceMinor=r.GetInt64(2) });
                }
                if(list.Count==0) throw new InvalidOperationException("No held cart.");
                cmd.CommandText="DELETE FROM held_lines WHERE hold_id IN (SELECT id FROM held_carts WHERE user_id=$u);"; cmd.ExecuteNonQuery();
                cmd.CommandText="DELETE FROM held_carts WHERE user_id=$u;"; cmd.ExecuteNonQuery();
                tx.Commit(); return list;
            }
        }
    }
}
