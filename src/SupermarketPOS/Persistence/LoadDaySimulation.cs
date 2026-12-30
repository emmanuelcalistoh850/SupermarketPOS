using System;
using System.Collections.Generic;
using System.IO;

namespace SupermarketPOS.Persistence
{
    // Deterministic load simulation against a disposable database only.
    internal static class LoadDaySimulation
    {
        private static void Check(bool ok,string label) { if(!ok) throw new Exception("Load simulation: "+label); }
        internal static void Run(string folder)
        {
            var db=new PosDatabase(Path.Combine(folder,"load-day.db")); db.Initialize();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            { cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('load-admin','test','admin');"; cmd.ExecuteNonQuery(); }
            var catalog=new ProductRepository(db);
            var stock=new StockService(db);
            var inventory=new InventoryRepository(db);
            var sales=new SaleService(db);
            var shifts=new ShiftService(db);
            var refunds=new RefundService(db);
            var products=new List<Product>();
            for(int i=0;i<100;i++)
            {
                string sku="LOAD-"+i.ToString("D3");
                catalog.Save(new Product { Sku=sku,Barcode=sku,Name="Load item "+i,Unit="each",PriceMinor=1000+i*10,CostMinor=500,Active=true });
                var p=catalog.Search(sku)[0]; products.Add(p);
                stock.Adjust(p.Id,1,100000,"Load opening");
            }
            sales.OpenShift(1,100000);
            long cash=0,mpesa=0;
            var receipts=new List<string>();
            for(int i=0;i<200;i++)
            {
                var p=products[i%100]; bool mobile=i%2==1;
                var lines=new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=1,ExpectedPriceMinor=p.PriceMinor } };
                var result=sales.Checkout(1,lines,mobile?"mpesa":"cash",p.PriceMinor,mobile?"LOAD-PAY-"+i:null,mobile);
                receipts.Add(result.Receipt);
                if(mobile) mpesa+=result.TotalMinor; else cash+=result.TotalMinor;
            }
            var s=shifts.Summary(1);
            Check(s.SalesCount==200 && s.Cash==cash && s.Mpesa==mpesa,"shift totals");
            foreach(var p in products) Check(inventory.GetStock(p.Sku)[0].QuantityMilli==98000,"stock after load");
            for(int i=0;i<10;i++)
            {
                bool mobile=i%2==1;
                refunds.Refund(1,receipts[i],"Load return",mobile,mobile?"LOAD-REF-"+i:null);
            }
            for(int i=0;i<100;i++) Check(inventory.GetStock(products[i].Sku)[0].QuantityMilli==(i<10?99000:98000),"stock after returns");
            s=shifts.Summary(1);
            Check(s.Cash==cash-((1000L+1020+1040+1060+1080)),"cash returns");
            Check(s.Mpesa==mpesa-((1010L+1030+1050+1070+1090)),"mobile returns");
            Check(shifts.Close(1,s.ExpectedCash)==0,"close reconciliation");
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT count(*) FROM sales;"; Check(Convert.ToInt64(cmd.ExecuteScalar())==200,"sale count");
                cmd.CommandText="SELECT count(*) FROM returns;"; Check(Convert.ToInt64(cmd.ExecuteScalar())==10,"return count");
                cmd.CommandText="PRAGMA integrity_check;"; Check(Convert.ToString(cmd.ExecuteScalar())=="ok","integrity");
                cmd.CommandText="PRAGMA foreign_key_check;"; using(var r=cmd.ExecuteReader()) Check(!r.Read(),"foreign keys");
            }
            string backup=Path.Combine(folder,"load-backup.db"); db.Backup(backup);
            string restored=Path.Combine(folder,"load-restored.db"); OfflineRestore.Restore(backup,restored);
            Check(new ProductRepository(new PosDatabase(restored)).Search("LOAD-000").Count==1,"restored catalog");
        }
    }
}
