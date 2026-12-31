using System;
using System.Collections.Generic;
using System.IO;

namespace SupermarketPOS.Persistence
{
    // Functional edge cases, not a penetration test. Uses a disposable database.
    internal static class EdgeCaseSimulation
    {
        private static void Check(bool ok,string label) { if(!ok) throw new Exception("Edge case: "+label); }
        private static void Reject(Action action,string label)
        {
            try { action(); }
            catch(ArgumentException) { return; }
            catch(InvalidOperationException) { return; }
            throw new Exception("Expected rejection: "+label);
        }
        internal static void Run(string folder)
        {
            var db=new PosDatabase(Path.Combine(folder,"edge-cases.db")); db.Initialize();
            var auth=new AuthService(db);
            Check(auth.NeedsSetup(),"first run");
            Check(auth.Login("unknown","password")==null,"unregistered login");
            Check(auth.Login("","")==null,"empty login");
            Reject(()=>auth.CreateFirstAdmin("","password123"),"blank admin");
            Reject(()=>auth.CreateFirstAdmin("admin","short"),"short password");
            auth.CreateFirstAdmin("admin","test-password-123");
            Check(!auth.NeedsSetup(),"setup completed");
            Reject(()=>auth.CreateFirstAdmin("second","test-password-123"),"repeat setup");
            var admin=auth.Login("admin","test-password-123"); Check(admin!=null,"admin login");
            Check(auth.Login("admin","wrong")==null,"wrong password");
            auth.CreateCashier(admin.Id,"cashier","test-password-123");
            var cashier=auth.Login("cashier","test-password-123"); Check(cashier!=null,"cashier login");
            Reject(()=>auth.CreateCashier(cashier.Id,"other","test-password-123"),"cashier creates account");
            var cat=new CategoryReports(db);
            Reject(()=>cat.CreateCategory(cashier.Id,"Denied"),"cashier creates category");
            Reject(()=>cat.CreateCategory(admin.Id,"  "),"empty category");
            Reject(()=>cat.Read(-1),"negative threshold");
            Reject(()=>cat.Read(1000001),"large threshold");
            var catalog=new ProductRepository(db);
            Reject(()=>catalog.Save(new Product { Sku=" ",Name="x",Unit="each" }),"blank SKU");
            Reject(()=>catalog.Save(new Product { Sku="A",Name="x",Unit="each",PriceMinor=-1 }),"negative price");
            Check(catalog.FindExactCode("unknown")==null && catalog.FindExactCode(" ")==null,"unknown barcode");
            catalog.Save(new Product { Sku="EDGE",Barcode="EDGE",Name="Edge",Unit="each",PriceMinor=101,CostMinor=50,Active=true });
            var p=catalog.Search("EDGE")[0];
            var stock=new StockService(db);
            Reject(()=>stock.Adjust(p.Id,admin.Id,0,"reason"),"zero adjustment");
            Reject(()=>stock.Adjust(p.Id,admin.Id,1000," "),"missing reason");
            Reject(()=>stock.Adjust(p.Id,cashier.Id,1000,"reason"),"cashier adjustment");
            stock.Adjust(p.Id,admin.Id,3000,"Opening");
            var sales=new SaleService(db);
            var lines=new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=1,ExpectedPriceMinor=101 } };
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",101,null,false),"no shift");
            Reject(()=>sales.OpenShift(cashier.Id,-1),"negative opening");
            sales.OpenShift(cashier.Id,1000);
            Reject(()=>sales.OpenShift(cashier.Id,0),"duplicate shift");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",100,null,false),"short cash");
            Reject(()=>sales.Checkout(cashier.Id,lines,"mpesa",101,"",true),"missing reference");
            Reject(()=>sales.Checkout(cashier.Id,lines,"mpesa",101,"REF",false),"unconfirmed payment");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",101,null,false,-1),"negative discount");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",101,null,false,10001),"excess discount");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",101,null,false,0,10001),"excess tax");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",101,null,false,10000),"zero total");
            Reject(()=>sales.Checkout(cashier.Id,new List<SaleItem> { lines[0],lines[0] },"cash",1000,null,false),"duplicate product");
            Reject(()=>sales.Checkout(cashier.Id,new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=0,ExpectedPriceMinor=101 } },"cash",1000,null,false),"zero quantity");
            Reject(()=>sales.Checkout(cashier.Id,new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=4,ExpectedPriceMinor=101 } },"cash",1000,null,false),"oversell");
            var inv=new InventoryRepository(db);
            Check(inv.GetStock("EDGE")[0].QuantityMilli==3000,"rejections preserve stock");
            var summary=new ShiftService(db).Summary(cashier.Id);
            Check(summary.SalesCount==0 && summary.Cash==0 && summary.Mpesa==0,"rejections preserve totals");
            var sale=sales.Checkout(cashier.Id,lines,"cash",200,null,false,5000,1600);
            Check(sale.DiscountMinor==51 && sale.TaxMinor==7 && sale.TotalMinor==50 && sale.ChangeMinor==150,"rounding");
            var hold=new HeldCartService(db); hold.Hold(cashier.Id,lines);
            p.PriceMinor=102; catalog.Save(p);
            Reject(()=>hold.Resume(cashier.Id),"held price changed");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",200,null,false),"stale price");
            p.PriceMinor=101; catalog.Save(p);
            Check(hold.Resume(cashier.Id).Count==1,"held cart retained after rejection");
            // Opening float 1000 + net cash sale 50 = 1050; count one minor unit short.
            Check(new ShiftService(db).Close(cashier.Id,1049)==-1,"short cash variance");
            Reject(()=>sales.Checkout(cashier.Id,lines,"cash",200,null,false),"closed shift");
            Check(inv.GetStock("EDGE")[0].QuantityMilli==2000,"final stock");
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="PRAGMA integrity_check;"; Check(Convert.ToString(cmd.ExecuteScalar())=="ok","integrity");
                cmd.CommandText="PRAGMA foreign_key_check;"; using(var r=cmd.ExecuteReader()) Check(!r.Read(),"foreign keys");
            }
        }
    }
}
