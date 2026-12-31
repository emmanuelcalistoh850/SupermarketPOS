using System;
using System.Collections.Generic;
using System.IO;

namespace SupermarketPOS.Persistence
{
    // Isolated deterministic business-day scenarios. Never opens the production database.
    internal static class BusinessDaySimulation
    {
        internal static void Run(string folder)
        {
            int passed=0;
            foreach(string method in new[]{"cash","mpesa"})
            foreach(int quantity in new[]{1,2,5})
            foreach(int discount in new[]{0,1000})
            foreach(int tax in new[]{0,1600})
            {
                string label=method+" qty="+quantity+" discount="+discount+" tax="+tax;
                try
                {
                    string path=Path.Combine(folder,"scenario-"+passed+".db");
                    var db=new PosDatabase(path); db.Initialize();
                    using(var c=db.Open()) using(var cmd=c.CreateCommand())
                    {
                        cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('sim-admin','test-only','admin');";
                        cmd.ExecuteNonQuery();
                    }
                    var catalog=new ProductRepository(db);
                    catalog.Save(new Product { Sku="SIM-A",Barcode="SIM-A",Name="Test A",Unit="each",PriceMinor=12500,CostMinor=8000,Active=true });
                    catalog.Save(new Product { Sku="SIM-B",Barcode="SIM-B",Name="Test B",Unit="each",PriceMinor=7500,CostMinor=5000,Active=true });
                    var a=catalog.Search("SIM-A")[0]; var b=catalog.Search("SIM-B")[0];
                    var stock=new StockService(db);
                    stock.Adjust(a.Id,1,10000,"Simulation opening");
                    stock.Adjust(b.Id,1,10000,"Simulation opening");
                    var sales=new SaleService(db); sales.OpenShift(1,20000);
                    var lines=new List<SaleItem> {
                        new SaleItem { ProductId=a.Id,Quantity=quantity,ExpectedPriceMinor=12500 },
                        new SaleItem { ProductId=b.Id,Quantity=1,ExpectedPriceMinor=7500 }
                    };
                    long subtotal=quantity*12500L+7500;
                    long d=(long)decimal.Round(subtotal*(decimal)discount/10000,0,MidpointRounding.AwayFromZero);
                    long t=(long)decimal.Round((subtotal-d)*(decimal)tax/(10000+tax),0,MidpointRounding.AwayFromZero);
                    long total=subtotal-d;
                    var result=sales.Checkout(1,lines,method,total+5000,method=="mpesa"?"SIM-REF":null,method=="mpesa",discount,tax);
                    Check(result.TotalMinor==total && result.DiscountMinor==d && result.TaxMinor==t,"Totals");
                    Check(result.ChangeMinor==(method=="cash"?5000:0),"Change");
                    var inv=new InventoryRepository(db);
                    Check(inv.GetStock("SIM-A")[0].QuantityMilli==10000-quantity*1000 && inv.GetStock("SIM-B")[0].QuantityMilli==9000,"Stock");
                    var summary=new ShiftService(db).Summary(1);
                    Check(summary.SalesCount==1 && summary.Cash==(method=="cash"?total:0) && summary.Mpesa==(method=="mpesa"?total:0),"Shift totals");
                    long before=inv.GetStock("SIM-A")[0].QuantityMilli;
                    bool rejected=false;
                    try { sales.Checkout(1,new List<SaleItem> { new SaleItem { ProductId=a.Id,Quantity=100,ExpectedPriceMinor=12500 } },"cash",9999999,null,false); }
                    catch(InvalidOperationException) { rejected=true; }
                    Check(rejected && inv.GetStock("SIM-A")[0].QuantityMilli==before,"Insufficient stock rollback");
                    if(method=="mpesa")
                    {
                        rejected=false;
                        try { sales.Checkout(1,lines,method,total,"SIM-REF",true,discount,tax); }
                        catch(InvalidOperationException) { rejected=true; }
                        Check(rejected && inv.GetStock("SIM-A")[0].QuantityMilli==before,"Duplicate payment rollback");
                    }
                    var shifts=new ShiftService(db);
                    Check(shifts.Close(1,20000+(method=="cash"?total:0))==0,"Cash reconciliation");
                    using(var c=db.Open()) using(var cmd=c.CreateCommand())
                    {
                        cmd.CommandText="SELECT count(*) FROM sales;"; Check(Convert.ToInt64(cmd.ExecuteScalar())==1,"Sale count");
                        cmd.CommandText="PRAGMA foreign_key_check;"; using(var r=cmd.ExecuteReader()) Check(!r.Read(),"Foreign keys");
                    }
                    passed++;
                }
                catch(Exception ex) { throw new Exception("Business-day scenario failed: "+label,ex); }
            }
            File.WriteAllText(Path.Combine(folder,"simulation-results.txt"),"Passed "+passed+" deterministic business-day scenarios.");
        }
        private static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
    }
}
