using System;
using System.Collections.Generic;
using System.Globalization;
namespace SupermarketPOS.Persistence
{
    internal sealed class RefundService
    {
        private readonly PosDatabase db;
        internal RefundService(PosDatabase db) { this.db=db; }
        // Null selection refunds all remaining quantities. Selection keys are sale-line IDs;
        // quantities are milliunits. Only single-payment sales are supported.
        internal void Refund(long admin,string receipt,string reason,bool confirmed,string refundReference,
            IDictionary<long,long> selection=null)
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
                cmd.CommandText="SELECT id,total_minor FROM sales WHERE receipt_no=$r;";
                long sale,total;
                using(var r=cmd.ExecuteReader())
                { if(!r.Read()) throw new InvalidOperationException("Receipt not found."); sale=r.GetInt64(0); total=r.GetInt64(1); }
                cmd.Parameters.AddWithValue("$sale",sale);
                cmd.CommandText="SELECT method,amount_minor FROM payments WHERE sale_id=$sale;";
                long cashPaid=0, mpesaPaid=0;
                using(var r=cmd.ExecuteReader())
                {
                    while(r.Read())
                    {
                        string method=r.GetString(0); long paid=r.GetInt64(1);
                        if(method=="cash") cashPaid=checked(cashPaid+paid);
                        else if(method=="mpesa") mpesaPaid=checked(mpesaPaid+paid);
                        else throw new InvalidOperationException("Unsupported payment method.");
                    }
                }
                if(checked(cashPaid+mpesaPaid)!=total||total<=0) throw new InvalidOperationException("Payment total mismatch.");
                if(mpesaPaid>0&&(!confirmed||string.IsNullOrWhiteSpace(refundReference))) throw new ArgumentException("Confirm merchant refund and enter refund reference.");
                if(mpesaPaid>0)
                {
                    cmd.Parameters.AddWithValue("$ref",refundReference.Trim());
                    cmd.CommandText="SELECT count(*) FROM refund_allocations WHERE method='mpesa' AND reference=$ref;";
                    if(Convert.ToInt32(cmd.ExecuteScalar())!=0) throw new InvalidOperationException("Refund reference already used.");
                }
                cmd.CommandText="SELECT coalesce(sum(total_minor),0) FROM returns WHERE sale_id=$sale;";
                long priorRefund=Convert.ToInt64(cmd.ExecuteScalar());
                var rows=new List<RefundLine>(); long gross=0; int matched=0;
                cmd.CommandText=@"SELECT l.id,l.product_id,l.qty_milli,l.line_total_minor,
                  coalesce((SELECT sum(x.qty_milli) FROM return_lines x WHERE x.sale_line_id=l.id),0)
                  FROM sale_lines l WHERE l.sale_id=$sale ORDER BY l.id;";
                using(var r=cmd.ExecuteReader())
                {
                    while(r.Read())
                    {
                        long id=r.GetInt64(0), product=r.GetInt64(1), qty=r.GetInt64(2), line=r.GetInt64(3), prior=r.GetInt64(4);
                        long before=gross; gross=checked(gross+line);
                        long take=0;
                        if(selection==null) take=qty-prior;
                        else if(selection.TryGetValue(id,out take)) { matched++; if(take<=0) throw new ArgumentException("Invalid return quantity."); }
                        if(prior>qty||take>qty-prior) throw new InvalidOperationException("Return exceeds remaining quantity.");
                        if(take>0) rows.Add(new RefundLine { Id=id, Product=product, Qty=take, OriginalQty=qty, Prior=prior, Gross=line, Before=before });
                    }
                }
                if(selection!=null&&matched!=selection.Count) throw new ArgumentException("Unknown sale line.");
                if(rows.Count==0||gross<=0) throw new InvalidOperationException("No refundable items.");
                long amount=0;
                foreach(var line in rows)
                {
                    // Allocate the sale's net total across lines using cumulative rounding,
                    // then across quantities using cumulative rounding. Final return receives the remainder.
                    long start=Round((decimal)total*line.Before/gross);
                    long end=Round((decimal)total*(line.Before+line.Gross)/gross);
                    long allocated=end-start;
                    line.Amount=Round((decimal)allocated*(line.Prior+line.Qty)/line.OriginalQty)
                        -Round((decimal)allocated*line.Prior/line.OriginalQty);
                    amount=checked(amount+line.Amount);
                }
                long mpesaRefund=Round((decimal)mpesaPaid*(priorRefund+amount)/total)-Round((decimal)mpesaPaid*priorRefund/total);
                long cashRefund=checked(amount-mpesaRefund);
                string now=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                cmd.Parameters.AddWithValue("$t",now); cmd.Parameters.AddWithValue("$reason",reason.Trim()); cmd.Parameters.AddWithValue("$total",amount);
                cmd.CommandText="INSERT INTO returns(sale_id,user_id,created_utc,reason,total_minor) VALUES($sale,$u,$t,$reason,$total);"; cmd.ExecuteNonQuery();
                cmd.CommandText="SELECT last_insert_rowid();"; long ret=Convert.ToInt64(cmd.ExecuteScalar());
                cmd.Parameters.AddWithValue("$ret",ret);
                foreach(var line in rows)
                {
                    cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$ret",ret); cmd.Parameters.AddWithValue("$line",line.Id);
                    cmd.Parameters.AddWithValue("$q",line.Qty); cmd.Parameters.AddWithValue("$amount",line.Amount);
                    cmd.CommandText="INSERT INTO return_lines(return_id,sale_line_id,qty_milli,amount_minor) VALUES($ret,$line,$q,$amount);"; cmd.ExecuteNonQuery();
                    cmd.Parameters.AddWithValue("$p",line.Product); cmd.Parameters.AddWithValue("$u",admin); cmd.Parameters.AddWithValue("$t",now);
                    cmd.CommandText="INSERT INTO stock_movements(product_id,qty_milli,kind,reference_id,user_id,created_utc) VALUES($p,$q,'return',$ret,$u,$t);"; cmd.ExecuteNonQuery();
                }
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$ret",ret); cmd.Parameters.AddWithValue("$shift",shift);
                // Legacy link identifies the shift; allocations are the authoritative payment breakdown.
                cmd.Parameters.AddWithValue("$method",mpesaPaid>0?"mpesa":"cash");
                cmd.Parameters.AddWithValue("$ref",mpesaPaid>0?(object)refundReference.Trim():DBNull.Value);
                cmd.CommandText="INSERT INTO refund_links(return_id,shift_id,method,reference) VALUES($ret,$shift,$method,$ref);"; cmd.ExecuteNonQuery();
                if(cashRefund>0) InsertAllocation(cmd,ret,"cash",cashRefund,null);
                if(mpesaRefund>0) InsertAllocation(cmd,ret,"mpesa",mpesaRefund,refundReference.Trim());
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$ret",ret);
                cmd.Parameters.AddWithValue("$u",admin); cmd.Parameters.AddWithValue("$t",now); cmd.Parameters.AddWithValue("$reason",reason.Trim());
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'refund','return',$ret,$t,$reason);"; cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }
        private static void InsertAllocation(Microsoft.Data.Sqlite.SqliteCommand cmd,long id,string method,long amount,string reference)
        {
            cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$ret",id); cmd.Parameters.AddWithValue("$m",method);
            cmd.Parameters.AddWithValue("$a",amount); cmd.Parameters.AddWithValue("$ref",(object)reference??DBNull.Value);
            cmd.CommandText="INSERT INTO refund_allocations(return_id,method,amount_minor,reference) VALUES($ret,$m,$a,$ref);"; cmd.ExecuteNonQuery();
        }
        internal sealed class AvailableLine
        {
            public long Id, RemainingMilli;
            public string Name;
        }
        internal List<AvailableLine> Available(string receipt)
        {
            var lines=new List<AvailableLine>();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT l.id,l.product_name,l.qty_milli-coalesce((SELECT sum(x.qty_milli) FROM return_lines x WHERE x.sale_line_id=l.id),0)
                  FROM sale_lines l JOIN sales s ON s.id=l.sale_id WHERE s.receipt_no=$r ORDER BY l.id;";
                cmd.Parameters.AddWithValue("$r",(receipt??"").Trim());
                using(var r=cmd.ExecuteReader()) while(r.Read())
                    if(r.GetInt64(2)>0) lines.Add(new AvailableLine { Id=r.GetInt64(0),Name=r.GetString(1),RemainingMilli=r.GetInt64(2) });
            }
            return lines;
        }
        private static long Round(decimal value) { return checked((long)decimal.Round(value,0,MidpointRounding.AwayFromZero)); }
        private sealed class RefundLine
        {
            public long Id,Product,Qty,OriginalQty,Prior,Gross,Before,Amount;
        }
    }
}
