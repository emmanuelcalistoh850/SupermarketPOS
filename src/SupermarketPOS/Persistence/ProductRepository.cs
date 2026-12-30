using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal sealed class Product
    {
        public long Id { get; set; }
        public long? CategoryId { get; set; }
        public string Sku { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public long PriceMinor { get; set; }
        public long CostMinor { get; set; }
        public bool Active { get; set; }
    }

    internal sealed class ProductRepository
    {
        private readonly PosDatabase db;
        internal ProductRepository(PosDatabase db) { this.db = db; }

        internal List<Product> Search(string search)
        {
            var result = new List<Product>();
            using (var c = db.Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = @"SELECT id,sku,barcode,name,unit,price_minor,cost_minor,active,category_id
FROM products WHERE instr(lower(name),lower($q))>0 OR instr(lower(sku),lower($q))>0
OR instr(coalesce(barcode,''),$q)>0 ORDER BY name,sku LIMIT 500;";
                cmd.Parameters.AddWithValue("$q", search ?? "");
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) result.Add(new Product { Id=r.GetInt64(0), Sku=r.GetString(1),
                        Barcode=r.IsDBNull(2)?null:r.GetString(2), Name=r.GetString(3), Unit=r.GetString(4),
                        PriceMinor=r.GetInt64(5), CostMinor=r.GetInt64(6), Active=r.GetInt32(7)==1, CategoryId=r.IsDBNull(8)?(long?)null:r.GetInt64(8) });
            }
            return result;
        }

        internal Product FindExactCode(string code)
        {
            if(string.IsNullOrWhiteSpace(code)) return null;
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT id,sku,barcode,name,unit,price_minor,cost_minor,active,category_id FROM products WHERE active=1 AND (barcode=$q OR sku=$q) ORDER BY CASE WHEN barcode=$q THEN 0 ELSE 1 END LIMIT 1;";
                cmd.Parameters.AddWithValue("$q",code.Trim());
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read()) return null;
                    return new Product { Id=r.GetInt64(0),Sku=r.GetString(1),Barcode=r.IsDBNull(2)?null:r.GetString(2),Name=r.GetString(3),Unit=r.GetString(4),PriceMinor=r.GetInt64(5),CostMinor=r.GetInt64(6),Active=r.GetInt32(7)==1, CategoryId=r.IsDBNull(8)?(long?)null:r.GetInt64(8) };
                }
            }
        }

        internal Product Get(long id)
        {
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT id,sku,barcode,name,unit,price_minor,cost_minor,active,category_id FROM products WHERE id=$id AND active=1;";
                cmd.Parameters.AddWithValue("$id",id);
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read()) throw new InvalidOperationException("Product unavailable.");
                    return new Product { Id=r.GetInt64(0),Sku=r.GetString(1),Barcode=r.IsDBNull(2)?null:r.GetString(2),Name=r.GetString(3),Unit=r.GetString(4),PriceMinor=r.GetInt64(5),CostMinor=r.GetInt64(6),Active=true, CategoryId=r.IsDBNull(8)?(long?)null:r.GetInt64(8) };
                }
            }
        }
        internal void Save(Product p)
        {
            if (string.IsNullOrWhiteSpace(p.Sku) || string.IsNullOrWhiteSpace(p.Name) ||
                string.IsNullOrWhiteSpace(p.Unit) || p.PriceMinor < 0 || p.CostMinor < 0)
                throw new ArgumentException("SKU, name, unit and non-negative prices are required.");
            using (var c = db.Open())
            using (var tx = c.BeginTransaction())
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = p.Id == 0
                    ? "INSERT INTO products(sku,barcode,name,unit,price_minor,cost_minor,active,category_id) VALUES($sku,$bar,$name,$unit,$price,$cost,$active,$cat);"
                    : "UPDATE products SET sku=$sku,barcode=$bar,name=$name,unit=$unit,price_minor=$price,cost_minor=$cost,active=$active,category_id=$cat WHERE id=$id;";
                cmd.Parameters.AddWithValue("$cat", (object)p.CategoryId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$sku", p.Sku.Trim());
                cmd.Parameters.AddWithValue("$bar", string.IsNullOrWhiteSpace(p.Barcode)? (object)DBNull.Value : p.Barcode.Trim());
                cmd.Parameters.AddWithValue("$name", p.Name.Trim());
                cmd.Parameters.AddWithValue("$unit", p.Unit.Trim());
                cmd.Parameters.AddWithValue("$price", p.PriceMinor);
                cmd.Parameters.AddWithValue("$cost", p.CostMinor);
                cmd.Parameters.AddWithValue("$active", p.Active?1:0);
                if (p.Id != 0) cmd.Parameters.AddWithValue("$id",p.Id);
                if (cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Product was not saved.");
                tx.Commit();
            }
        }
    }
}
