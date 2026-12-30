using System;
using System.Collections.Generic;
using System.IO;
namespace SupermarketPOS.Persistence
{
    // Opt-in, disposable, sequential throughput test. Not a hardware benchmark.
    internal static class ExtendedLoadSimulation
    {
        internal static void Run()
        {
            string folder=Path.Combine(Path.GetTempPath(),"SupermarketPOS-load-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var db=new PosDatabase(Path.Combine(folder,"load.db")); db.Initialize();
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                { cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('load-admin','test','admin');"; cmd.ExecuteNonQuery(); }
                var catalog=new ProductRepository(db);
                catalog.Save(new Product { Sku="EXT-001",Barcode="EXT-001",Name="Load item",Unit="each",PriceMinor=1000,CostMinor=600,Active=true });
                var p=catalog.Search("EXT-001")[0];
                var stock=new StockService(db); stock.Adjust(p.Id,1,5000000,"Load opening");
                var sales=new SaleService(db); sales.OpenShift(1,100000);
                var lines=new List<SaleItem> { new SaleItem { ProductId=p.Id,Quantity=1,ExpectedPriceMinor=1000 } };
                var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<5000;i++) sales.Checkout(1,lines,"cash",1000,null,false);
                timer.Stop();
                var summary=new ShiftService(db).Summary(1);
                if(summary.SalesCount!=5000 || summary.Cash!=5000000) throw new Exception("Load totals mismatch");
                if(new InventoryRepository(db).GetStock("EXT-001")[0].QuantityMilli!=0) throw new Exception("Load stock mismatch");
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                {
                    cmd.CommandText="PRAGMA integrity_check;";
                    if(Convert.ToString(cmd.ExecuteScalar())!="ok") throw new Exception("Load integrity failed");
                    cmd.CommandText="PRAGMA foreign_key_check;";
                    using(var reader=cmd.ExecuteReader()) if(reader.Read()) throw new Exception("Load foreign key failure");
                }
                string backup=Path.Combine(folder,"backup.db"); db.Backup(backup);
                string restored=Path.Combine(folder,"restored.db"); OfflineRestore.Restore(backup,restored);
                var restoredSummary=new ShiftService(new PosDatabase(restored)).Summary(1);
                if(restoredSummary.SalesCount!=5000 || restoredSummary.Cash!=5000000) throw new Exception("Load restore mismatch");
                File.WriteAllText(Path.Combine(Path.GetTempPath(),"SupermarketPOS-load-result.txt"),"PASS: 5000 sequential sales; elapsed ms="+timer.ElapsedMilliseconds);
            }
            finally { try { Directory.Delete(folder,true); } catch(IOException) { } }
        }
    }
}
