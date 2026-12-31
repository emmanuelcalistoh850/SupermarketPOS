using System;
using System.Collections.Generic;
namespace SupermarketPOS.Persistence
{
    internal sealed class ReceiptEntry
    {
        public string Receipt { get; set; }
        public string Date { get; set; }
        public string Method { get; set; }
        public string Reference { get; set; }
        public long Total { get; set; }
        public string Display { get { return Date+"  "+Receipt+"  KES "+(Total/100m).ToString("N2")+"  "+Method; } }
    }
    internal sealed class ReceiptHistory
    {
        private readonly PosDatabase db;
        internal ReceiptHistory(PosDatabase db) { this.db=db; }
        internal List<ReceiptEntry> Recent(long user)
        {
            var list=new List<ReceiptEntry>();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT s.receipt_no,s.created_utc,group_concat(p.method,' + '),max(p.reference),s.total_minor
                  FROM sales s JOIN payments p ON p.sale_id=s.id
                  WHERE s.user_id=$u GROUP BY s.id ORDER BY s.id DESC LIMIT 100;";
                cmd.Parameters.AddWithValue("$u",user);
                using(var r=cmd.ExecuteReader()) while(r.Read())
                    list.Add(new ReceiptEntry { Receipt=r.GetString(0),Date=r.GetString(1),Method=r.GetString(2),Reference=r.IsDBNull(3)?null:r.GetString(3),Total=r.GetInt64(4) });
            }
            return list;
        }
        internal SaleResult Load(long user,string receipt)
        {
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT s.id,s.total_minor,sum(coalesce(p.tender_minor,p.amount_minor)),s.discount_minor,s.tax_minor,sum(CASE WHEN p.method='cash' THEN p.amount_minor ELSE 0 END),sum(CASE WHEN p.method='mpesa' THEN p.amount_minor ELSE 0 END),max(p.reference),s.created_utc,(SELECT username FROM users WHERE id=s.user_id)
                  FROM sales s JOIN payments p ON p.sale_id=s.id WHERE s.user_id=$u AND s.receipt_no=$r GROUP BY s.id;";
                cmd.Parameters.AddWithValue("$u",user); cmd.Parameters.AddWithValue("$r",receipt);
                long id; var result=new SaleResult { Receipt=receipt, Lines=new List<ReceiptLine>() };
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read()) throw new InvalidOperationException("Receipt not found.");
                    id=r.GetInt64(0); result.TotalMinor=r.GetInt64(1); result.TenderMinor=r.GetInt64(2);
                    result.CashMinor=r.GetInt64(5); result.MpesaMinor=r.GetInt64(6); result.PaymentReference=r.IsDBNull(7)?null:r.GetString(7); result.ChangeMinor=result.TenderMinor-result.TotalMinor; result.DiscountMinor=r.GetInt64(3); result.TaxMinor=r.GetInt64(4); result.CreatedUtc=r.GetString(8); result.Cashier=r.GetString(9);
                }
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$id",id);
                cmd.CommandText="SELECT product_name,qty_milli,unit_price_minor,line_total_minor FROM sale_lines WHERE sale_id=$id ORDER BY id;";
                using(var r=cmd.ExecuteReader()) while(r.Read())
                    result.Lines.Add(new ReceiptLine { Name=r.GetString(0),Quantity=r.GetInt64(1)/1000,UnitPriceMinor=r.GetInt64(2),TotalMinor=r.GetInt64(3) });
                return result;
            }
        }
    }
}
