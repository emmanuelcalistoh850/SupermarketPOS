using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace SupermarketPOS.Persistence
{
    // Offline maintenance only: caller must stop the POS and ensure no other process
    // has the database open. Never call while the application is running.
    internal static class OfflineRestore
    {
        internal static void Restore(string backupPath, string databasePath)
        {
            string source = Path.GetFullPath(backupPath), target = Path.GetFullPath(databasePath);
            if (string.Equals(source,target,StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Source and destination must differ.");
            if (!File.Exists(source)) throw new FileNotFoundException("Backup not found.",source);
            string folder = Path.GetDirectoryName(target);
            Directory.CreateDirectory(folder);
            string staged = Path.Combine(folder, "restore-" + Guid.NewGuid().ToString("N") + ".db");
            string previous = target + ".before-restore-" + Guid.NewGuid().ToString("N");
            try
            {
                var read = new SqliteConnectionStringBuilder { DataSource=source, Mode=SqliteOpenMode.ReadOnly, Pooling=false };
                using (var input = new SqliteConnection(read.ToString()))
                {
                    input.Open();
                    using (var cmd = input.CreateCommand())
                    {
                        cmd.CommandText="PRAGMA integrity_check;";
                        if (Convert.ToString(cmd.ExecuteScalar())!="ok") throw new InvalidDataException("Invalid backup.");
                        cmd.CommandText="PRAGMA user_version;";
                        int version=Convert.ToInt32(cmd.ExecuteScalar());
                        if (version<1 || version>PosDatabase.CurrentSchemaVersion) throw new InvalidDataException("Unsupported backup version.");
                        cmd.CommandText="SELECT count(*) FROM sqlite_master WHERE type='table' AND name IN ('products','categories','users','sales','stock_movements','payments','shifts','audit_log');";
                        if(Convert.ToInt32(cmd.ExecuteScalar())!=8) throw new InvalidDataException("Not a supported POS database.");
                        cmd.CommandText="PRAGMA foreign_key_check;";
                        using (var rows=cmd.ExecuteReader())
                            if (rows.Read()) throw new InvalidDataException("Backup has foreign key violations.");
                    }
                    var write = new SqliteConnectionStringBuilder { DataSource=staged, Mode=SqliteOpenMode.ReadWriteCreate, Pooling=false };
                    using (var output = new SqliteConnection(write.ToString()))
                    { output.Open(); input.BackupDatabase(output); }
                }
                // SQLite sidecars may contain uncheckpointed data; refuse rather than discard them.
                if (File.Exists(target+"-wal") || File.Exists(target+"-shm") || File.Exists(target+"-journal"))
                    throw new IOException("Database sidecar exists. Close the POS and recover the database first.");
                if (File.Exists(target)) File.Replace(staged,target,previous);
                else File.Move(staged,target);
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }
    }
}
