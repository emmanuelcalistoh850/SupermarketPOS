using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal sealed class StockItem
    {
        public long ProductId { get; set; }
        public string Sku { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public long QuantityMilli { get; set; }
        public decimal Quantity { get { return QuantityMilli / 1000m; } }
    }

    internal sealed class InventoryRepository
    {
        private readonly PosDatabase db;
        internal InventoryRepository(PosDatabase db) { this.db=db; }
        internal List<StockItem> GetStock(string search)
        {
            var items=new List<StockItem>();
            using (var c=db.Open())
            using (var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT p.id,p.sku,p.name,p.unit,coalesce(sum(m.qty_milli),0)
FROM products p LEFT JOIN stock_movements m ON m.product_id=p.id
WHERE instr(lower(p.name),lower($q))>0 OR instr(lower(p.sku),lower($q))>0
OR instr(coalesce(p.barcode,''),$q)>0
GROUP BY p.id,p.sku,p.name,p.unit ORDER BY p.name,p.sku;";
                cmd.Parameters.AddWithValue("$q",search??"");
                using (var r=cmd.ExecuteReader())
                    while(r.Read()) items.Add(new StockItem { ProductId=r.GetInt64(0), Sku=r.GetString(1),
                        Name=r.GetString(2), Unit=r.GetString(3), QuantityMilli=r.GetInt64(4) });
            }
            return items;
        }
    }
}
