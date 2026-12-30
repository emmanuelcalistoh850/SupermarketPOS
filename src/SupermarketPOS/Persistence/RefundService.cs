using System;
using System.Globalization;
namespace SupermarketPOS.Persistence
{
    internal sealed class RefundService
    {
        private readonly PosDatabase db;
        internal RefundService(PosDatabase db) { this.db=db; }
        internal void Refund(long admin,string receipt,string reason,bool confirmed,string refundReference)
        {
            if(string.IsNullOrWhiteSpace(receipt)||string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Receipt and reason required.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx; cmd.Parameters.AddWithValue("$u",admin);
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1 AND role='admin';";
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Administrator required.");
                cmd.CommandText="SELECT id FROM shifts WHERE user_id=$u AND closed_utc IS NULL;";
                object shift=cmd.ExecuteScalar(); if(shift==null) throw new InvalidOperationException("Open an administrator shift first.");
                cmd.Parameters.AddWithValue("$r",receipt.Trim());
                cmd.CommandText=@"SELECT s.id,s.total_minor,p.method FROM sales s JOIN payments p ON p.sale_id=s.id WHERE s.receipt_no=$r;";
                long sale,total; string method;
                using(var r=cmd.ExecuteReader())
                { if(!r.Read()) throw new InvalidOperationException("Receipt not found."); sale=r.GetInt64(0); total=r.GetInt64(1); method=r.GetString(2); }
                if(method=="mpesa"&&(!confirmed||string.IsNullOrWhiteSpace(refundReference))) throw new ArgumentException("Confirm merchant refund and enter refund reference.");
                cmd.Parameters.AddWithValue("$sale",sale);
                cmd.CommandText="SELECT count(*) FROM returns WHERE sale_id=$sale;";
                if(Convert.ToInt32(cmd.ExecuteScalar())!=0) throw new InvalidOperationException("Sale already refunded.");
                if(method=="mpesa")
                {
                    cmd.Parameters.AddWithValue("$ref",refundReference.Trim());
                    cmd.CommandText="SELECT count(*) FROM refund_links WHERE method='mpesa' AND reference=$ref;";
                    if(Convert.ToInt32(cmd.ExecuteScalar())!=0) throw new InvalidOperationException("Refund reference already used.");
                }
                string now=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                cmd.Parameters.AddWithValue("$t",now); cmd.Parameters.AddWithValue("$reason",reason.Trim()); cmd.Parameters.AddWithValue("$total",total);
                cmd.CommandText="INSERT INTO returns(sale_id,user_id,created_utc,reason,total_minor) VALUES($sale,$u,$t,$reason,$total);"; cmd.ExecuteNonQuery();
                cmd.CommandText="SELECT last_insert_rowid();"; long ret=Convert.ToInt64(cmd.ExecuteScalar());
                cmd.Parameters.AddWithValue("$ret",ret);
                cmd.CommandText="INSERT INTO return_lines(return_id,sale_line_id,qty_milli,amount_minor) SELECT $ret,id,qty_milli,line_total_minor FROM sale_lines WHERE sale_id=$sale;"; cmd.ExecuteNonQuery();
                cmd.CommandText=@"INSERT INTO stock_movements(product_id,qty_milli,kind,reference_id,user_id,created_utc)
                  SELECT product_id,qty_milli,'return',$ret,$u,$t FROM sale_lines WHERE sale_id=$sale;"; cmd.ExecuteNonQuery();
                cmd.Parameters.AddWithValue("$shift",shift); cmd.Parameters.AddWithValue("$method",method);
                if(method!="mpesa") cmd.Parameters.AddWithValue("$ref",DBNull.Value);
                cmd.CommandText="INSERT INTO refund_links(return_id,shift_id,method,reference) VALUES($ret,$shift,$method,$ref);"; cmd.ExecuteNonQuery();
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'refund','return',$ret,$t,$reason);"; cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }
    }
}
