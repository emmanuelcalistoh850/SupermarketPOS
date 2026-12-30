using System;
using System.Collections.Generic;
namespace SupermarketPOS.Persistence
{
    internal sealed class CategoryStock
    {
        public long CategoryId { get; set; }
        public string Category { get; set; }
        public long? OwnerId { get; set; }
        public string Owner { get; set; }
        public int Products { get; set; }
        public int OutOfStock { get; set; }
        public int LowStock { get; set; }
        public decimal CostValue { get; set; }
        public decimal RetailValue { get; set; }
    }
    internal sealed class StaffChoice
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public override string ToString() { return Name; }
    }
    internal sealed class CategoryReports
    {
        private readonly PosDatabase db;
        internal CategoryReports(PosDatabase db) { this.db=db; }
        // Current active products; values use current catalog cost and selling price.
        // Low stock excludes zero and negative stock; quantities of unlike units are not added.
        internal List<CategoryStock> Read(decimal threshold)
        {
            if(threshold<0 || threshold>1000000) throw new ArgumentOutOfRangeException("threshold");
            var rows=new List<CategoryStock>();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"WITH balances AS (
 SELECT p.id,p.category_id,p.cost_minor,p.price_minor,coalesce(sum(m.qty_milli),0) qty
 FROM products p LEFT JOIN stock_movements m ON m.product_id=p.id
 WHERE p.active=1 GROUP BY p.id,p.category_id,p.cost_minor,p.price_minor
)
SELECT coalesce(k.id,0),coalesce(k.name,'Uncategorized'),a.user_id,coalesce(u.username,'Unassigned'),
 count(b.id),coalesce(sum(CASE WHEN b.id IS NOT NULL AND b.qty<=0 THEN 1 ELSE 0 END),0),
 coalesce(sum(CASE WHEN b.qty>0 AND b.qty<=$limit THEN 1 ELSE 0 END),0),
 coalesce(sum(b.qty*b.cost_minor),0),coalesce(sum(b.qty*b.price_minor),0)
FROM categories k LEFT JOIN balances b ON b.category_id=k.id
LEFT JOIN category_owners a ON a.category_id=k.id LEFT JOIN users u ON u.id=a.user_id
GROUP BY k.id,k.name,a.user_id,u.username
UNION ALL
SELECT 0,'Uncategorized',NULL,'Unassigned',count(*),
 coalesce(sum(CASE WHEN qty<=0 THEN 1 ELSE 0 END),0),
 coalesce(sum(CASE WHEN qty>0 AND qty<=$limit THEN 1 ELSE 0 END),0),
 coalesce(sum(qty*cost_minor),0),coalesce(sum(qty*price_minor),0)
FROM balances WHERE category_id IS NULL;";
                cmd.Parameters.AddWithValue("$limit",(long)decimal.Floor(threshold*1000m));
                using(var r=cmd.ExecuteReader()) while(r.Read())
                    rows.Add(new CategoryStock { CategoryId=r.GetInt64(0),Category=r.GetString(1),
                        OwnerId=r.IsDBNull(2)?(long?)null:r.GetInt64(2),Owner=r.GetString(3),
                        Products=r.GetInt32(4),OutOfStock=r.GetInt32(5),LowStock=r.GetInt32(6),
                        CostValue=Convert.ToDecimal(r.GetValue(7))/100000m,
                        RetailValue=Convert.ToDecimal(r.GetValue(8))/100000m });
            }
            return rows;
        }
        internal List<StockItem> Products(long categoryId)
        {
            var list=new List<StockItem>();
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT p.id,p.sku,p.name,p.unit,coalesce(sum(m.qty_milli),0)
FROM products p LEFT JOIN stock_movements m ON m.product_id=p.id
WHERE p.active=1 AND ((@c=0 AND p.category_id IS NULL) OR p.category_id=@c)
GROUP BY p.id,p.sku,p.name,p.unit ORDER BY p.name,p.sku;";
                cmd.Parameters.AddWithValue("@c",categoryId);
                using(var r=cmd.ExecuteReader()) while(r.Read()) list.Add(new StockItem {
                    ProductId=r.GetInt64(0),Sku=r.GetString(1),Name=r.GetString(2),Unit=r.GetString(3),QuantityMilli=r.GetInt64(4) });
            }
            return list;
        }
        internal List<StaffChoice> Categories()
        {
            var list=new List<StaffChoice> { new StaffChoice { Id=0,Name="Uncategorized" } };
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT id,name FROM categories WHERE active=1 ORDER BY name;";
                using(var r=cmd.ExecuteReader()) while(r.Read()) list.Add(new StaffChoice { Id=r.GetInt64(0),Name=r.GetString(1) });
            }
            return list;
        }
        internal void CreateCategory(long adminId,string name)
        {
            if(string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name required.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="INSERT INTO categories(name) SELECT $n WHERE EXISTS(SELECT 1 FROM users WHERE id=$a AND active=1 AND role='admin');";
                cmd.Parameters.AddWithValue("$n",name.Trim()); cmd.Parameters.AddWithValue("$a",adminId);
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Administrator required.");
                tx.Commit();
            }
        }
        internal List<StaffChoice> Staff()
        {
            var list=new List<StaffChoice> { new StaffChoice { Id=0,Name="Unassigned" } };
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT id,username FROM users WHERE active=1 ORDER BY username;";
                using(var r=cmd.ExecuteReader()) while(r.Read()) list.Add(new StaffChoice { Id=r.GetInt64(0),Name=r.GetString(1) });
            }
            return list;
        }
        internal void Assign(long adminId,long categoryId,long ownerId)
        {
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$a AND role='admin' AND active=1;";
                cmd.Parameters.AddWithValue("$a",adminId);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Administrator required.");
                cmd.CommandText="SELECT count(*) FROM categories WHERE id=$c;";
                cmd.Parameters.AddWithValue("$c",categoryId);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Category not found.");
                if(ownerId!=0)
                {
                    cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1;";
                    cmd.Parameters.AddWithValue("$u",ownerId);
                    if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Active staff member required.");
                }
                cmd.CommandText="DELETE FROM category_owners WHERE category_id=$c;";
                cmd.ExecuteNonQuery();
                if(ownerId!=0)
                {
                    cmd.CommandText="INSERT INTO category_owners(category_id,user_id) VALUES($c,$u);";
                    cmd.ExecuteNonQuery();
                }
                cmd.CommandText=@"INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details)
VALUES($a,'assign_owner','category',$c,$t,$d);";
                cmd.Parameters.AddWithValue("$t",DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$d","Owner ID: "+ownerId);
                cmd.ExecuteNonQuery(); tx.Commit();
            }
        }
    }
}
