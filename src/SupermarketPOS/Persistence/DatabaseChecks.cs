using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal static class DatabaseChecks
    {
        private static void RunStage(string name, Action action)
        {
            try { action(); }
            catch (Exception ex) { throw new InvalidOperationException("Database test stage failed: " + name, ex); }
        }

        internal static void Run()
        {
            string folder = Path.Combine(Path.GetTempPath(), "SupermarketPOS-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                RunStage("BusinessDaySimulation", () => BusinessDaySimulation.Run(folder));
                RunStage("EdgeCaseSimulation", () => EdgeCaseSimulation.Run(folder));
                RunStage("RefundDaySimulation", () => RefundDaySimulation.Run(folder));
                RunStage("LoadDaySimulation", () => LoadDaySimulation.Run(folder));
                RunStage("CategoryShiftSimulation", () => CategoryShiftSimulation.Run(folder));
                var db = new PosDatabase(Path.Combine(folder, "test.db"));
                db.Initialize();
                db.Initialize();
                using (var c = db.Open())
                {
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.CommandText = "PRAGMA integrity_check;";
                        if (Convert.ToString(cmd.ExecuteScalar()) != "ok") throw new Exception("Integrity check failed.");
                        cmd.CommandText = "PRAGMA foreign_keys;";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new Exception("Foreign keys disabled.");
                        cmd.CommandText = "PRAGMA user_version;";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != PosDatabase.CurrentSchemaVersion) throw new Exception("Unexpected schema version.");
                        cmd.CommandText = "INSERT INTO products(sku,name,category_id,price_minor) VALUES('FK-TEST','Test',-1,100);";
                        bool rejected = false;
                        try { cmd.ExecuteNonQuery(); }
                        catch (SqliteException ex) { if (ex.SqliteErrorCode != 19) throw; rejected = true; }
                        if (!rejected) throw new Exception("Foreign key violation accepted.");
                    }
                    using (var tx = c.BeginTransaction())
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "INSERT INTO categories(name) VALUES('Rollback test');";
                        cmd.ExecuteNonQuery();
                        tx.Rollback();
                    }
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM categories;";
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 0) throw new Exception("Rollback failed.");
                    }
                }
                var catalog = new ProductRepository(db);
                catalog.Save(new Product { Sku="TEST-001", Barcode="123456", Name="Test product",
                    Unit="each", PriceMinor=12500, CostMinor=9000, Active=true });
                var products = catalog.Search("123456");
                if (products.Count != 1 || products[0].PriceMinor != 12500) throw new Exception("Catalog search failed.");
                products[0].PriceMinor = 13000;
                catalog.Save(products[0]);
                if (catalog.Search("TEST-001")[0].PriceMinor != 13000) throw new Exception("Catalog update failed.");
                using (var c=db.Open())
                using (var cmd=c.CreateCommand())
                {
                    cmd.CommandText="INSERT INTO users(username,password_hash,role) VALUES('test-admin','test-only','admin');";
                    cmd.ExecuteNonQuery();
                }
                var stock=new StockService(db);
                stock.Adjust(products[0].Id,1,10000,"Opening test");
                stock.Adjust(products[0].Id,1,-2000,"Correction test");
                bool negativeRejected=false;
                try { stock.Adjust(products[0].Id,1,-9000,"Invalid"); }
                catch (InvalidOperationException) { negativeRejected=true; }
                if (!negativeRejected || new InventoryRepository(db).GetStock("TEST-001")[0].QuantityMilli!=8000)
                    throw new Exception("Stock adjustment verification failed.");
                if (new MovementRepository(db).Recent().Count!=2) throw new Exception("Movement history failed.");
                var auth=new AuthService(db);
                auth.CreateCashier(1,"test-cashier","test-password-123");
                var cashier=auth.Login("test-cashier","test-password-123");
                if(cashier==null || auth.Login("test-cashier","wrong")!=null) throw new Exception("Login verification failed.");
                var categories=new CategoryReports(db);
                categories.CreateCategory(1,"Test category");
                var category=categories.Categories()[1];
                var product=catalog.Search("TEST-001")[0];
                product.CategoryId=category.Id; catalog.Save(product);
                categories.Assign(1,category.Id,2);
                bool denied=false;
                try { categories.Assign(2,category.Id,1); } catch(InvalidOperationException) { denied=true; }
                if(!denied) throw new Exception("Category assignment authorization failed.");
                var categoryRows=categories.Read(10);
                var categoryRow=categoryRows.Find(x=>x.CategoryId==category.Id);
                if(categoryRow==null || categoryRow.OwnerId!=2 || categoryRow.Products!=1 || categoryRow.OutOfStock!=0 || categoryRow.LowStock!=1)
                    throw new Exception("Category report failed.");
                var detail=categories.Products(category.Id);
                if(detail.Count!=1 || detail[0].QuantityMilli!=8000) throw new Exception("Category detail failed.");
                categories.Assign(1,category.Id,0);
                if(categories.Read(10).Find(x=>x.CategoryId==category.Id).OwnerId!=null) throw new Exception("Unassign failed.");
                categories.Assign(1,category.Id,2);
                var sales=new SaleService(db);
                sales.OpenShift(cashier.Id,0);
                var lines=new System.Collections.Generic.List<SaleItem> {
                    new SaleItem { ProductId=products[0].Id,Quantity=2,ExpectedPriceMinor=13000 } };
                bool insufficient=false;
                try { sales.Checkout(cashier.Id,lines,"cash",100,null,false); }
                catch(InvalidOperationException) { insufficient=true; }
                if(!insufficient) throw new Exception("Insufficient cash accepted.");
                var sale=sales.Checkout(cashier.Id,lines,"cash",30000,null,false);
                if(sale.TotalMinor!=26000 || sale.ChangeMinor!=4000 || new InventoryRepository(db).GetStock("TEST-001")[0].QuantityMilli!=6000)
                    throw new Exception("Cash checkout verification failed.");
                var mpesa=sales.Checkout(cashier.Id,lines,"mpesa",26000,"TEST-REF",true);
                bool duplicate=false;
                try { sales.Checkout(cashier.Id,lines,"mpesa",26000,"TEST-REF",true); }
                catch(InvalidOperationException) { duplicate=true; }
                if(!duplicate || new InventoryRepository(db).GetStock("TEST-001")[0].QuantityMilli!=4000)
                    throw new Exception("M-Pesa duplicate or rollback verification failed.");
                var holds=new HeldCartService(db);
                holds.Hold(cashier.Id,lines);
                if(holds.Resume(cashier.Id).Count!=1) throw new Exception("Held cart failed.");
                var history=new ReceiptHistory(db);
                var restoredSale=history.Load(cashier.Id,sale.Receipt);
                if(restoredSale.TenderMinor!=30000 || restoredSale.ChangeMinor!=4000 || restoredSale.Lines.Count!=1)
                    throw new Exception("Receipt persistence failed.");
                var shifts=new ShiftService(db);
                var summary=shifts.Summary(cashier.Id);
                if(summary.Cash!=26000 || summary.Mpesa!=26000 || summary.SalesCount!=2)
                    throw new Exception("Shift totals failed.");
                if(shifts.Close(cashier.Id,25900)!=-100) throw new Exception("Shift variance failed.");
                bool closed=false;
                try { sales.Checkout(cashier.Id,lines,"cash",30000,null,false); }
                catch(InvalidOperationException) { closed=true; }
                if(!closed) throw new Exception("Closed shift accepted sale.");
                sales.OpenShift(1,0);
                var refunds=new RefundService(db);
                refunds.Refund(1,sale.Receipt,"Test return",false,null);
                bool twice=false;
                try { refunds.Refund(1,sale.Receipt,"Duplicate",false,null); }
                catch(InvalidOperationException) { twice=true; }
                if(!twice || shifts.Summary(1).Cash!=-26000) throw new Exception("Refund reconciliation failed.");
                // Phase 9: invalid operations must not mutate stock or sales.
                long beforeStock=new InventoryRepository(db).GetStock("TEST-001")[0].QuantityMilli;
                long beforeSales;
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                { cmd.CommandText="SELECT count(*) FROM sales;"; beforeSales=Convert.ToInt64(cmd.ExecuteScalar()); }
                Action<Action> expectRejected = action => {
                    bool rejected=false;
                    try { action(); }
                    catch(ArgumentException) { rejected=true; }
                    catch(InvalidOperationException) { rejected=true; }
                    if(!rejected) throw new Exception("Invalid operation was accepted.");
                };
                expectRejected(()=>sales.Checkout(1,new System.Collections.Generic.List<SaleItem>(),"cash",0,null,false));
                expectRejected(()=>sales.Checkout(1,lines,"mpesa",26000,"UNCONFIRMED",false));
                expectRejected(()=>sales.Checkout(1,lines,"mpesa",26000," ",true));
                expectRejected(()=>sales.Checkout(1,lines,"cash",30000,null,false,10001));
                expectRejected(()=>sales.Checkout(1,new System.Collections.Generic.List<SaleItem> {
                    new SaleItem { ProductId=products[0].Id,Quantity=1,ExpectedPriceMinor=1 }
                },"cash",30000,null,false));
                expectRejected(()=>sales.Checkout(1,new System.Collections.Generic.List<SaleItem> {
                    new SaleItem { ProductId=products[0].Id,Quantity=999999,ExpectedPriceMinor=13000 }
                },"cash",30000,null,false));
                expectRejected(()=>sales.OpenShift(1,0));
                if(new InventoryRepository(db).GetStock("TEST-001")[0].QuantityMilli!=beforeStock)
                    throw new Exception("Rejected operation changed stock.");
                using(var c=db.Open()) using(var cmd=c.CreateCommand())
                {
                    cmd.CommandText="SELECT count(*) FROM sales;";
                    if(Convert.ToInt64(cmd.ExecuteScalar())!=beforeSales) throw new Exception("Rejected operation created a sale.");
                    cmd.CommandText="PRAGMA foreign_key_check;";
                    using(var rows=cmd.ExecuteReader()) if(rows.Read()) throw new Exception("Foreign key violation after transactions.");
                }
                bool invalidRestore=false;
                string invalid=Path.Combine(folder,"invalid.db");
                File.WriteAllText(invalid,"not a SQLite database");
                try { OfflineRestore.Restore(invalid,Path.Combine(folder,"invalid-target.db")); }
                catch(Exception) { invalidRestore=true; }
                if(!invalidRestore || File.Exists(Path.Combine(folder,"invalid-target.db")))
                    throw new Exception("Invalid backup was accepted.");
                string backup = Path.Combine(folder, "backup.db");
                db.Backup(backup);
                var copy = new PosDatabase(backup);
                using (var c = copy.Open())
                using (var cmd = c.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA integrity_check;";
                    if (Convert.ToString(cmd.ExecuteScalar()) != "ok") throw new Exception("Backup integrity failed.");
                    cmd.CommandText = "PRAGMA user_version;";
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != PosDatabase.CurrentSchemaVersion) throw new Exception("Backup version mismatch.");
                }
                string restored = Path.Combine(folder, "restored.db");
                OfflineRestore.Restore(backup, restored);
                var restoredCatalog = new ProductRepository(new PosDatabase(restored));
                if (restoredCatalog.Search("TEST-001")[0].PriceMinor != 13000)
                    throw new Exception("Restore verification failed.");
                OfflineRestore.Restore(backup,restored);
                if(new ProductRepository(new PosDatabase(restored)).Search("TEST-001").Count!=1)
                    throw new Exception("Replacement restore failed.");
                bool protectedBackup = false;
                try { db.Backup(backup); }
                catch (IOException) { protectedBackup = true; }
                if (!protectedBackup) throw new Exception("Backup overwrite was not prevented.");
            }
            finally
            {
                // Cleanup must not mask the original test failure.
                try { Directory.Delete(folder, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
