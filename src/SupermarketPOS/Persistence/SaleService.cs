using System;
using System.Collections.Generic;
using System.Globalization;

namespace SupermarketPOS.Persistence
{
    internal sealed class SaleItem
    {
        public long ProductId { get; set; }
        public long Quantity { get; set; } // whole units
        public long ExpectedPriceMinor { get; set; }
    }
    internal sealed class SaleResult
    {
        public string Receipt { get; set; }
        public long TotalMinor { get; set; }
        public long ChangeMinor { get; set; }
        public long TenderMinor { get; set; }
        public long DiscountMinor { get; set; }
        public long TaxMinor { get; set; }
        public List<ReceiptLine> Lines { get; set; }
        public long CashMinor, MpesaMinor;
        public string PaymentReference;
        public string CreatedUtc, Cashier;
    }
    internal sealed class ReceiptLine
    {
        public string Name { get; set; }
        public long Quantity { get; set; }
        public long UnitPriceMinor { get; set; }
        public long TotalMinor { get; set; }
    }
    internal sealed class SaleService
    {
        private readonly PosDatabase db;
        internal SaleService(PosDatabase db) { this.db=db; }
        internal SaleResult Checkout(long userId,IList<SaleItem> items,string method,long tender,string reference,bool confirmed,int discountBps=0,int taxBps=0)
        {
            if(method!="cash"&&method!="mpesa") throw new ArgumentException("Invalid payment method.");
            return CheckoutSplit(userId,items,method=="cash"?tender:0,method=="mpesa"?-1:0,reference,confirmed,discountBps,taxBps,method);
        }
        internal SaleResult CheckoutSplit(long userId,IList<SaleItem> items,long cashTender,long mpesa,string reference,bool confirmed,int discountBps=0,int taxBps=0,string legacyMethod=null)
        {
            if(legacyMethod!=null&&legacyMethod!="cash"&&legacyMethod!="mpesa") throw new ArgumentException("Invalid payment method.");
            if(cashTender<0||mpesa<0&&!(legacyMethod=="mpesa"&&mpesa==-1)) throw new ArgumentException("Invalid payment amount.");
            if(discountBps<0||discountBps>10000||taxBps<0||taxBps>10000) throw new ArgumentException("Invalid rate.");
            if(items==null||items.Count==0) throw new ArgumentException("Cart is empty.");

            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1;";
                cmd.Parameters.AddWithValue("$u",userId);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Active operator required.");
                long total=0;
                var names=new Dictionary<long,string>();
                var quantities=new Dictionary<long,long>();
                foreach(var item in items)
                {
                    if(item.Quantity<=0||quantities.ContainsKey(item.ProductId)) throw new ArgumentException("Invalid cart quantity.");
                    cmd.CommandText="SELECT name,price_minor FROM products WHERE id=$p AND active=1;";
                    cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$p",item.ProductId);
                    using(var r=cmd.ExecuteReader())
                    {
                        if(!r.Read()) throw new InvalidOperationException("Product unavailable.");
                        if(r.GetInt64(1)!=item.ExpectedPriceMinor) throw new InvalidOperationException("Price changed. Rebuild the cart.");
                        names[item.ProductId]=r.GetString(0);
                    }
                    cmd.CommandText="SELECT coalesce(sum(qty_milli),0) FROM stock_movements WHERE product_id=$p;";
                    if(Convert.ToInt64(cmd.ExecuteScalar())<checked(item.Quantity*1000)) throw new InvalidOperationException("Insufficient stock: "+names[item.ProductId]);
                    quantities.Add(item.ProductId,item.Quantity);
                    total=checked(total+checked(item.Quantity*item.ExpectedPriceMinor));
                }
                long discount=checked((long)decimal.Round(total*(decimal)discountBps/10000,0,MidpointRounding.AwayFromZero));
                // Shelf prices include VAT: record the VAT contained in the total, never add it.
                long tax=checked((long)decimal.Round((total-discount)*(decimal)taxBps/(10000+taxBps),0,MidpointRounding.AwayFromZero));
                total=checked(total-discount);
                if(total<=0) throw new InvalidOperationException("Sale total must be positive.");
                if(legacyMethod=="mpesa") mpesa=total;
                if(mpesa>total||mpesa<0) throw new ArgumentException("Invalid M-Pesa amount.");
                long cash=total-mpesa;
                if(cashTender<cash) throw new InvalidOperationException("Insufficient cash.");
                if(mpesa>0&&(!confirmed||string.IsNullOrWhiteSpace(reference)))
                    throw new ArgumentException("Verify merchant confirmation and enter the M-Pesa reference.");
                string now=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$u",userId);
                cmd.CommandText="SELECT id FROM shifts WHERE user_id=$u AND closed_utc IS NULL ORDER BY id DESC LIMIT 1;";
                object shift=cmd.ExecuteScalar();
                if(shift==null||shift==DBNull.Value) throw new InvalidOperationException("Open a shift before checkout.");
                if(mpesa>0)
                {
                    cmd.CommandText="SELECT count(*) FROM payments WHERE method='mpesa' AND reference=$ref;";
                    cmd.Parameters.AddWithValue("$ref",reference.Trim());
                    if(Convert.ToInt32(cmd.ExecuteScalar())!=0) throw new InvalidOperationException("M-Pesa reference already recorded.");
                }
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$u",userId);
                cmd.CommandText="SELECT username FROM users WHERE id=$u;";
                string cashier=Convert.ToString(cmd.ExecuteScalar(),CultureInfo.InvariantCulture);
                string receipt=Guid.NewGuid().ToString("N").ToUpperInvariant();
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$u",userId); cmd.Parameters.AddWithValue("$s",shift);
                cmd.Parameters.AddWithValue("$r",receipt); cmd.Parameters.AddWithValue("$t",now); cmd.Parameters.AddWithValue("$total",total);
                cmd.Parameters.AddWithValue("$discount",discount); cmd.Parameters.AddWithValue("$tax",tax);
                cmd.CommandText="INSERT INTO sales(receipt_no,shift_id,user_id,created_utc,total_minor,discount_minor,tax_minor) VALUES($r,$s,$u,$t,$total,$discount,$tax);";
                cmd.ExecuteNonQuery(); cmd.CommandText="SELECT last_insert_rowid();"; long sale=Convert.ToInt64(cmd.ExecuteScalar());
                foreach(var item in items)
                {
                    cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$sale",sale); cmd.Parameters.AddWithValue("$p",item.ProductId);
                    cmd.Parameters.AddWithValue("$name",names[item.ProductId]); cmd.Parameters.AddWithValue("$q",checked(item.Quantity*1000));
                    cmd.Parameters.AddWithValue("$price",item.ExpectedPriceMinor); cmd.Parameters.AddWithValue("$line",checked(item.Quantity*item.ExpectedPriceMinor));
                    cmd.CommandText="INSERT INTO sale_lines(sale_id,product_id,product_name,qty_milli,unit_price_minor,line_total_minor) VALUES($sale,$p,$name,$q,$price,$line);";
                    cmd.ExecuteNonQuery();
                    cmd.Parameters.AddWithValue("$u",userId); cmd.Parameters.AddWithValue("$t",now);
                    cmd.CommandText="INSERT INTO stock_movements(product_id,qty_milli,kind,reference_id,user_id,created_utc) VALUES($p,-$q,'sale',$sale,$u,$t);";
                    cmd.ExecuteNonQuery();
                }
                if(cash>0) InsertPayment(cmd,sale,"cash",cash,null,cashTender);
                if(mpesa>0) InsertPayment(cmd,sale,"mpesa",mpesa,reference.Trim(),mpesa);
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$u",userId); cmd.Parameters.AddWithValue("$sale",sale); cmd.Parameters.AddWithValue("$t",now);
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'checkout','sale',$sale,$t,'Payment recorded');";
                cmd.ExecuteNonQuery();
                tx.Commit();
                return new SaleResult { CreatedUtc=now,Cashier=cashier,Receipt=receipt,TotalMinor=total,DiscountMinor=discount,TaxMinor=tax,ChangeMinor=cashTender-cash, TenderMinor=cashTender, CashMinor=cash, MpesaMinor=mpesa, PaymentReference=mpesa>0?reference.Trim():null, Lines=BuildReceiptLines(items,names) };
            }
        }
        private static void InsertPayment(Microsoft.Data.Sqlite.SqliteCommand cmd,long sale,string method,long amount,string reference,long tender)
        {
            cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$sale",sale); cmd.Parameters.AddWithValue("$method",method);
            cmd.Parameters.AddWithValue("$total",amount); cmd.Parameters.AddWithValue("$ref",(object)reference??DBNull.Value);
            cmd.Parameters.AddWithValue("$tender",tender);
            cmd.CommandText="INSERT INTO payments(sale_id,method,amount_minor,reference,tender_minor) VALUES($sale,$method,$total,$ref,$tender);";
            cmd.ExecuteNonQuery();
        }
        private static List<ReceiptLine> BuildReceiptLines(IList<SaleItem> items, Dictionary<long,string> names)
        {
            var lines=new List<ReceiptLine>();
            foreach(var item in items) lines.Add(new ReceiptLine { Name=names[item.ProductId], Quantity=item.Quantity, UnitPriceMinor=item.ExpectedPriceMinor, TotalMinor=checked(item.Quantity*item.ExpectedPriceMinor) });
            return lines;
        }
        internal void OpenShift(long userId,long opening)
        {
            if(opening<0) throw new ArgumentException("Invalid opening cash.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx; cmd.Parameters.AddWithValue("$u",userId); cmd.Parameters.AddWithValue("$o",opening);
                cmd.Parameters.AddWithValue("$t",DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture));
                cmd.CommandText="INSERT INTO shifts(user_id,opened_utc,opening_minor) SELECT $u,$t,$o WHERE EXISTS(SELECT 1 FROM users WHERE id=$u AND active=1) AND NOT EXISTS(SELECT 1 FROM shifts WHERE user_id=$u AND closed_utc IS NULL);";
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Shift already open or user inactive.");
                tx.Commit();
            }
        }
    }
}
