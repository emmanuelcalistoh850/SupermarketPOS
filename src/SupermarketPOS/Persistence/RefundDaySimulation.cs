using System;
using System.Collections.Generic;
using System.IO;

namespace SupermarketPOS.Persistence
{
    internal static class RefundDaySimulation
    {
        private static void Check(bool ok,string label) { if(!ok) throw new Exception("Refund simulation: "+label); }
        internal static void Run(string folder)
        {
            foreach(string method in new[]{"cash","mpesa"})
            foreach(bool sameShift in new[]{true,false})
            {
                var db=new PosDatabase(Path.Combine(folder,"refund-"+method+"-"+sameShift+".db")); db.Initialize();
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                { cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('admin','test','admin');"; cmd.ExecuteNonQuery(); }
                var cat=new ProductRepository(db);
                cat.Save(new Product { Sku="R",Name="Return test",Unit="each",PriceMinor=12345,CostMinor=8000,Active=true });
                var p=cat.Search("R")[0]; new StockService(db).Adjust(p.Id,1,5000,"Opening");
                var sales=new SaleService(db); var shifts=new ShiftService(db); var refunds=new RefundService(db);
                sales.OpenShift(1,10000);
                var lines=new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=2,ExpectedPriceMinor=12345 } };
                var sale=sales.Checkout(1,lines,method,30000,method=="mpesa"?"PAY-1":null,method=="mpesa",1000,1600);
                if(!sameShift) { shifts.Close(1,shifts.Summary(1).ExpectedCash); sales.OpenShift(1,50000); }
                var inv=new InventoryRepository(db);
                Check(inv.GetStock("R")[0].QuantityMilli==3000,"sale stock");
                if(method=="mpesa")
                {
                    bool rejected=false;
                    try { refunds.Refund(1,sale.Receipt,"Return",false,null); } catch(ArgumentException) { rejected=true; }
                    Check(rejected && inv.GetStock("R")[0].QuantityMilli==3000,"unconfirmed refund");
                }
                refunds.Refund(1,sale.Receipt,"Returned",method=="mpesa",method=="mpesa"?"REFUND-1":null);
                Check(inv.GetStock("R")[0].QuantityMilli==5000,"restored stock");
                var summary=shifts.Summary(1);
                long expected=sameShift?0:-sale.TotalMinor;
                Check(summary.Cash==(method=="cash"?expected:0) && summary.Mpesa==(method=="mpesa"?expected:0),"refund totals");
                bool twice=false;
                try { refunds.Refund(1,sale.Receipt,"Duplicate",true,"REFUND-2"); } catch(InvalidOperationException) { twice=true; }
                Check(twice && inv.GetStock("R")[0].QuantityMilli==5000,"duplicate refund");
                Check(shifts.Close(1,summary.ExpectedCash)==0,"reconciliation");
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                { cmd.CommandText="PRAGMA foreign_key_check;"; using(var r=cmd.ExecuteReader()) Check(!r.Read(),"foreign keys"); }
            }
        }
    }
}
