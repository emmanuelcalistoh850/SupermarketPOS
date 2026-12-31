using System;
using System.Collections.Generic;
using System.IO;
namespace SupermarketPOS.Persistence
{
    internal static class CategoryShiftSimulation
    {
        private static void Check(bool condition,string message)
        { if(!condition) throw new Exception("Category shift simulation: "+message); }
        internal static void Run(string folder)
        {
            var db=new PosDatabase(Path.Combine(folder,"category-shifts.db")); db.Initialize();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('sim-admin','test','admin'),('sim-cashier','test','cashier');";
                cmd.ExecuteNonQuery();
                cmd.CommandText="INSERT INTO categories(name) VALUES('Groceries'),('Drinks'),('Household');";
                cmd.ExecuteNonQuery();
            }
            var catalog=new ProductRepository(db);
            var stock=new StockService(db);
            var products=new List<Product>();
            for(int i=0;i<3;i++)
            {
                string sku="CAT-"+i;
                catalog.Save(new Product { Sku=sku,Barcode=sku,Name=sku,Unit="each",CategoryId=i+1,PriceMinor=1000+i*500,CostMinor=500,Active=true });
                var p=catalog.Search(sku)[0]; products.Add(p);
                stock.Adjust(p.Id,1,10000,"Simulation opening");
            }
            var sales=new SaleService(db); var shifts=new ShiftService(db);
            sales.OpenShift(2,10000);
            var lines=new List<SaleItem>();
            foreach(var p in products) lines.Add(new SaleItem { ProductId=p.Id,Quantity=1,ExpectedPriceMinor=p.PriceMinor });
            var cash=sales.Checkout(2,lines,"cash",5000,null,false);
            var mobile=sales.Checkout(2,lines,"mpesa",4500,"CAT-MOBILE",true);
            Check(cash.TotalMinor==4500 && cash.ChangeMinor==500 && mobile.TotalMinor==4500,"sale totals");
            bool rejectedSale=false;
            try { sales.Checkout(2,lines,"mpesa",4500,"CAT-MOBILE",true); }
            catch(InvalidOperationException) { rejectedSale=true; }
            Check(rejectedSale,"duplicate M-Pesa rejected");
            rejectedSale=false;
            try { sales.Checkout(2,new[] { new SaleItem { ProductId=products[0].Id,Quantity=1,ExpectedPriceMinor=1 } },"cash",10000,null,false); }
            catch(InvalidOperationException) { rejectedSale=true; }
            Check(rejectedSale,"stale price rejected");
            rejectedSale=false;
            try { sales.Checkout(2,new[] { new SaleItem { ProductId=products[0].Id,Quantity=100,ExpectedPriceMinor=products[0].PriceMinor } },"cash",1000000,null,false); }
            catch(InvalidOperationException) { rejectedSale=true; }
            Check(rejectedSale,"insufficient stock rejected");
            foreach(var p in products) Check(new InventoryRepository(db).GetStock(p.Sku)[0].QuantityMilli==8000,"failed checkout leaves stock unchanged "+p.Sku);
            var summary=shifts.Summary(2);
            Check(summary.SalesCount==2 && summary.Cash==4500 && summary.Mpesa==4500,"cashier totals");
            Check(shifts.Close(2,14500)==0,"cashier close");
            sales.OpenShift(1,10000);
            var refunds=new RefundService(db);
            refunds.Refund(1,cash.Receipt,"Prior shift cash",false,null);
            refunds.Refund(1,mobile.Receipt,"Prior shift mobile",true,"CAT-REFUND");
            summary=shifts.Summary(1);
            Check(summary.Cash==-4500 && summary.Mpesa==-4500 && summary.ExpectedCash==5500,"refund reconciliation");
            bool rejected=false;
            try { refunds.Refund(1,cash.Receipt,"Duplicate",false,null); }
            catch(InvalidOperationException) { rejected=true; }
            Check(rejected,"duplicate refund");
            foreach(var p in products) Check(new InventoryRepository(db).GetStock(p.Sku)[0].QuantityMilli==10000,"stock restored "+p.Sku);
            var receiving=new PurchaseService(db);
            receiving.ReceiveInvoice(1,"Test supplier","DELIVERY-1",new[] {
                new PurchaseService.Line { Product=products[0].Id, QuantityMilli=2000, CostMinor=450 },
                new PurchaseService.Line { Product=products[1].Id, QuantityMilli=3000, CostMinor=600 }
            });
            rejected=false;
            try { receiving.Receive(1,products[0].Id,"Test supplier","DELIVERY-1",2000,450); }
            catch(InvalidOperationException) { rejected=true; }
            Check(rejected && new InventoryRepository(db).GetStock(products[0].Sku)[0].QuantityMilli==12000 && new InventoryRepository(db).GetStock(products[1].Sku)[0].QuantityMilli==13000,"multi-line and duplicate receiving");
            var partial=sales.Checkout(1,new[] { new SaleItem { ProductId=products[0].Id,Quantity=2,ExpectedPriceMinor=1000 } },"mpesa",0,"PARTIAL-SALE",true,1000,1600);
            Check(partial.TotalMinor==1800 && partial.TaxMinor==248,"discount and included VAT");
            long lineId;
            using(var c=db.Open()) using(var cmd=c.CreateCommand()) {
                cmd.CommandText="SELECT l.id FROM sale_lines l JOIN sales s ON s.id=l.sale_id WHERE s.receipt_no=$r;";
                cmd.Parameters.AddWithValue("$r",partial.Receipt); lineId=Convert.ToInt64(cmd.ExecuteScalar());
            }
            refunds.Refund(1,partial.Receipt,"Partial one",true,"PARTIAL-REF-1",new Dictionary<long,long> { {lineId,1000} });
            rejected=false;
            try { refunds.Refund(1,partial.Receipt,"Too many",true,"PARTIAL-REF-X",new Dictionary<long,long> { {lineId,2000} }); }
            catch(InvalidOperationException) { rejected=true; }
            Check(rejected,"over-refund rejected");
            refunds.Refund(1,partial.Receipt,"Remaining",true,"PARTIAL-REF-2",new Dictionary<long,long> { {lineId,1000} });
            Check(refunds.Available(partial.Receipt).Count==0,"fully returned");
            using(var c=db.Open()) using(var cmd=c.CreateCommand()) {
                cmd.CommandText="SELECT sum(t.total_minor) FROM returns t JOIN sales s ON s.id=t.sale_id WHERE s.receipt_no=$r;";
                cmd.Parameters.AddWithValue("$r",partial.Receipt);
                Check(Convert.ToInt64(cmd.ExecuteScalar())==partial.TotalMinor,"partial refund allocation");
            }
            Check(shifts.Close(1,5500)==0,"refund shift close");
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="PRAGMA integrity_check;";
                Check(Convert.ToString(cmd.ExecuteScalar())=="ok","integrity");
                cmd.CommandText="PRAGMA foreign_key_check;";
                using(var r=cmd.ExecuteReader()) Check(!r.Read(),"foreign keys");
            }
        }
    }
}
