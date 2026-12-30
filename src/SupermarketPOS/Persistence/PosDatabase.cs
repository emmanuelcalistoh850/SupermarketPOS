using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    internal sealed class PosDatabase
    {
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
                if (version > 2)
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
