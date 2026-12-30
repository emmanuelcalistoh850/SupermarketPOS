using System;
using System.Collections.Generic;

namespace SupermarketPOS.Persistence
{
    internal sealed class Movement
    {
        public string Time { get; set; }
        public string Product { get; set; }
        public string Kind { get; set; }
        public decimal Quantity { get; set; }
        public string User { get; set; }
    }
    internal sealed class MovementRepository
    {
        private readonly PosDatabase db;
        internal MovementRepository(PosDatabase db) { this.db=db; }
        internal List<Movement> Recent()
        {
            var rows=new List<Movement>();
            using(var c=db.Open())
            using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT m.created_utc,p.name,m.kind,m.qty_milli,u.username
FROM stock_movements m JOIN products p ON p.id=m.product_id
JOIN users u ON u.id=m.user_id ORDER BY m.id DESC LIMIT 500;";
                using(var r=cmd.ExecuteReader())
                    while(r.Read()) rows.Add(new Movement { Time=r.GetString(0),Product=r.GetString(1),
                        Kind=r.GetString(2),Quantity=r.GetInt64(3)/1000m,User=r.GetString(4) });
            }
            return rows;
        }
    }
}
