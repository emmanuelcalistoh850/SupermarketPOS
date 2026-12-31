using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal sealed class PosDatabase
    {
        internal const int CurrentSchemaVersion = 6;
        public string DatabasePath { get; private set; }

        public PosDatabase(string databasePath)
        {
            DatabasePath = Path.GetFullPath(databasePath);
        }

        public SqliteConnection Open()
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true,
                Pooling = false
            };
            var connection = new SqliteConnection(builder.ToString());
            try { connection.Open(); return connection; }
            catch { connection.Dispose(); throw; }
        }

        public void Initialize()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath));
            using (var connection = Open())
            using (var transaction = connection.BeginTransaction())
            {
                int version;
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = "PRAGMA user_version;";
                    version = Convert.ToInt32(command.ExecuteScalar());
                }
                if (version > CurrentSchemaVersion)
                    throw new InvalidOperationException("Database version is newer than this application.");
                if (version == 0)
                {
                    using (var command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandText = Schema.V1;
                        command.ExecuteNonQuery();
                        command.CommandText = "PRAGMA user_version = 1;";
                        command.ExecuteNonQuery();
                    }
                }
                if (version < 2)
                {
                    using (var command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandText = @"ALTER TABLE shifts ADD COLUMN counted_minor INTEGER;
ALTER TABLE shifts ADD COLUMN expected_minor INTEGER;
ALTER TABLE shifts ADD COLUMN variance_minor INTEGER;
ALTER TABLE payments ADD COLUMN tender_minor INTEGER;
PRAGMA user_version = 2;";
                        command.ExecuteNonQuery();
                    }
                }
                if (version < 3)
                {
                    using(var cmd=connection.CreateCommand())
                    {
                        cmd.Transaction=transaction;
                        cmd.CommandText=@"ALTER TABLE sales ADD COLUMN discount_minor INTEGER NOT NULL DEFAULT 0;
ALTER TABLE sales ADD COLUMN tax_minor INTEGER NOT NULL DEFAULT 0;
CREATE TABLE held_carts(id INTEGER PRIMARY KEY,user_id INTEGER NOT NULL UNIQUE REFERENCES users(id),created_utc TEXT NOT NULL);
CREATE TABLE held_lines(hold_id INTEGER NOT NULL REFERENCES held_carts(id) ON DELETE CASCADE,product_id INTEGER NOT NULL REFERENCES products(id),quantity INTEGER NOT NULL CHECK(quantity>0),price_minor INTEGER NOT NULL CHECK(price_minor>=0),PRIMARY KEY(hold_id,product_id));
CREATE TABLE refund_links(return_id INTEGER PRIMARY KEY REFERENCES returns(id),shift_id INTEGER NOT NULL REFERENCES shifts(id),method TEXT NOT NULL CHECK(method IN ('cash','mpesa')),reference TEXT);
PRAGMA user_version=3;";
                        cmd.ExecuteNonQuery();
                    }
                }
                if(version < 4)
                {
                    using(var cmd=connection.CreateCommand())
                    {
                        cmd.Transaction=transaction;
                        cmd.CommandText=@"CREATE TABLE category_owners(
 category_id INTEGER PRIMARY KEY REFERENCES categories(id),
 user_id INTEGER NOT NULL REFERENCES users(id));
PRAGMA user_version=4;";
                        cmd.ExecuteNonQuery();
                    }
                }
                if(version < 5)
                {
                    using(var cmd=connection.CreateCommand())
                    {
                        cmd.Transaction=transaction;
                        cmd.CommandText=@"CREATE TABLE expenses(
 id INTEGER PRIMARY KEY, category TEXT NOT NULL, description TEXT NOT NULL,
 amount_minor INTEGER NOT NULL CHECK(amount_minor>0), user_id INTEGER NOT NULL REFERENCES users(id),
 created_utc TEXT NOT NULL);
CREATE INDEX ix_expenses_created ON expenses(created_utc);
PRAGMA user_version=5;";
                        cmd.ExecuteNonQuery();
                    }
                }
                if (version < 6)
                {
                    using(var cmd=connection.CreateCommand())
                    {
                        cmd.Transaction=transaction;
                        cmd.CommandText=@"CREATE TABLE refund_allocations(
 return_id INTEGER NOT NULL REFERENCES returns(id), method TEXT NOT NULL CHECK(method IN ('cash','mpesa')),
 amount_minor INTEGER NOT NULL CHECK(amount_minor>=0), reference TEXT,
 PRIMARY KEY(return_id,method));
INSERT INTO refund_allocations(return_id,method,amount_minor,reference)
 SELECT f.return_id,f.method,r.total_minor,f.reference FROM refund_links f JOIN returns r ON r.id=f.return_id;
PRAGMA user_version=6;";
                        cmd.ExecuteNonQuery();
                    }
                }
                transaction.Commit();
            }
        }

        public void Backup(string destination)
        {
            string target = Path.GetFullPath(destination);
            if (string.Equals(target, DatabasePath, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Backup must use a different path.");
            // CreateNew prevents overwriting an existing backup.
            using (File.Open(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            try
            {
                var builder = new SqliteConnectionStringBuilder
                {
                    DataSource = target, Mode = SqliteOpenMode.ReadWrite, Pooling = false
                };
                using (var source = Open())
                using (var backup = new SqliteConnection(builder.ToString()))
                {
                    backup.Open();
                    source.BackupDatabase(backup);
                }
            }
            catch
            {
                if (File.Exists(target)) File.Delete(target);
                throw;
            }
        }
    }
}
