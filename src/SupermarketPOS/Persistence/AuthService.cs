using System;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;

namespace SupermarketPOS.Persistence
{
    internal sealed class Operator
    {
        public long Id { get; internal set; }
        public string Username { get; internal set; }
        public string Role { get; internal set; }
    }
    internal sealed class AuthService
    {
        private readonly PosDatabase db;
        internal AuthService(PosDatabase db) { this.db=db; }
        private static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-",""); }
        private static string Hash(string password, byte[] salt)
        {
            using(var k=new Rfc2898DeriveBytes(password,salt,210000,HashAlgorithmName.SHA256))
                return Hex(k.GetBytes(32));
        }
        internal void CreateFirstAdmin(string username,string password)
        {
            if(string.IsNullOrWhiteSpace(username)||password==null||password.Length<8)
                throw new ArgumentException("Username and password (at least 8 characters) required.");
            byte[] salt=new byte[16];
            using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string hash=Hex(salt)+":"+Hash(password,salt);
            using(var c=db.Open())
            using(var tx=c.BeginTransaction())
            using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="INSERT INTO users(username,password_hash,role) SELECT $u,$h,'admin' WHERE NOT EXISTS(SELECT 1 FROM users);";
                cmd.Parameters.AddWithValue("$u",username.Trim()); cmd.Parameters.AddWithValue("$h",hash);
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("An account already exists.");
                tx.Commit();
            }
        }
        internal void CreateCashier(long adminId,string username,string password)
        {
            if(string.IsNullOrWhiteSpace(username)||password==null||password.Length<8)
                throw new ArgumentException("Username and password (at least 8 characters) required.");
            byte[] salt=new byte[16]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string hash=Hex(salt)+":"+Hash(password,salt);
            using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand())
            {
                cmd.Transaction=tx;
                cmd.CommandText="INSERT INTO users(username,password_hash,role) SELECT $u,$h,'cashier' WHERE EXISTS(SELECT 1 FROM users WHERE id=$a AND active=1 AND role='admin');";
                cmd.Parameters.AddWithValue("$u",username.Trim()); cmd.Parameters.AddWithValue("$h",hash); cmd.Parameters.AddWithValue("$a",adminId);
                if(cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Administrator required.");
                tx.Commit();
            }
        }
        internal bool NeedsSetup()
        {
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            { cmd.CommandText="SELECT count(*) FROM users;"; return Convert.ToInt32(cmd.ExecuteScalar())==0; }
        }
        internal Operator Login(string username,string password)
        {
            using(var c=db.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText="SELECT id,username,role,password_hash FROM users WHERE username=$u AND active=1;";
                cmd.Parameters.AddWithValue("$u",(username??"").Trim());
                using(var r=cmd.ExecuteReader())
                {
                    if(!r.Read()) return null;
                    string[] parts=r.GetString(3).Split(':');
                    if(parts.Length!=2||parts[0].Length!=32||parts[1].Length!=64) return null;
                    byte[] salt=new byte[16];
                    try { for(int i=0;i<16;i++) salt[i]=byte.Parse(parts[0].Substring(i*2,2),NumberStyles.HexNumber,CultureInfo.InvariantCulture); }
                    catch(FormatException) { return null; }
                    string actual=Hash(password??"",salt); int diff=0;
                    for(int i=0;i<64;i++) diff|=actual[i]^parts[1][i];
                    if(diff!=0) return null;
                    return new Operator { Id=r.GetInt64(0),Username=r.GetString(1),Role=r.GetString(2) };
                }
            }
        }
    }
}
