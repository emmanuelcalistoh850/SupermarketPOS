using System;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal sealed class ShiftSummary
    {
        public long Id, Opening, Cash, Mpesa, SalesCount;
        public long ExpectedCash { get { return checked(Opening+Cash); } }
    }
    internal sealed class ShiftService
    {
        private readonly PosDatabase db;
        internal ShiftService(PosDatabase db) { this.db=db; }
        private static ShiftSummary Read(SqliteConnection c, SqliteTransaction tx, long user)
        {
            using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText=@"SELECT s.id,s.opening_minor,
                  coalesce(sum(CASE WHEN p.method='cash' THEN p.amount_minor ELSE 0 END),0)-coalesce((SELECT sum(a2.amount_minor) FROM refund_allocations a2 JOIN refund_links f ON f.return_id=a2.return_id WHERE f.shift_id=s.id AND a2.method='cash'),0),
                  coalesce(sum(CASE WHEN p.method='mpesa' THEN p.amount_minor ELSE 0 END),0)-coalesce((SELECT sum(a2.amount_minor) FROM refund_allocations a2 JOIN refund_links f ON f.return_id=a2.return_id WHERE f.shift_id=s.id AND a2.method='mpesa'),0),
                  count(DISTINCT a.id)
                  FROM shifts s LEFT JOIN sales a ON a.shift_id=s.id
                  LEFT JOIN payments p ON p.sale_id=a.id
                  WHERE s.user_id=$u AND s.closed_utc IS NULL
                  GROUP BY s.id,s.opening_minor;";
                cmd.Parameters.AddWithValue("$u",user);
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read()) throw new InvalidOperationException("No open shift.");
                    return new ShiftSummary { Id=r.GetInt64(0),Opening=r.GetInt64(1),Cash=r.GetInt64(2),Mpesa=r.GetInt64(3),SalesCount=r.GetInt64(4) };
                }
            }
        }
        internal ShiftSummary Summary(long user)
        {
            using(var c=db.Open()) using(var tx=c.BeginTransaction())
            { var s=Read(c,tx,user); tx.Commit(); return s; }
        }
        internal long Close(long user,long counted)
        {
            if(counted<0) throw new ArgumentException("Counted cash cannot be negative.");
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1;";
                cmd.Parameters.AddWithValue("$u",user);
                if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Active operator required.");
                var s=Read(c,tx,user); long variance=checked(counted-s.ExpectedCash);
                string now=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
                cmd.Parameters.Clear(); cmd.Parameters.AddWithValue("$id",s.Id);
                cmd.Parameters.AddWithValue("$u",user); cmd.Parameters.AddWithValue("$t",now);
                cmd.Parameters.AddWithValue("$counted",counted); cmd.Parameters.AddWithValue("$expected",s.ExpectedCash);
                cmd.Parameters.AddWithValue("$variance",variance);
                cmd.CommandText=@"UPDATE shifts SET closed_utc=$t,counted_minor=$counted,expected_minor=$expected,variance_minor=$variance
                  WHERE id=$id AND user_id=$u AND closed_utc IS NULL;";
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Shift already closed.");
                cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'close','shift',$id,$t,$variance);";
                cmd.ExecuteNonQuery(); tx.Commit(); return variance;
            }
        }
    }
}
