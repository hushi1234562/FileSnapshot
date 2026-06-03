using Microsoft.Data.Sqlite;
using FileSnapshot.Core;

namespace FileSnapshot.Database;

public class SnapshotRepository
{
    private readonly string _dbPath;

    public SnapshotRepository(string dbPath)
    {
        _dbPath = dbPath;
    }

    public void Initialize()
{
    using var conn = new SqliteConnection($"Data Source={_dbPath}");
    conn.Open();

    var cmd = conn.CreateCommand();
    cmd.CommandText =
    """
    CREATE TABLE IF NOT EXISTS Files
    (
        Id INTEGER PRIMARY KEY,
        FileName TEXT,
        RelativePath TEXT,
        Size INTEGER,
        LastModified TEXT,
        Sha256 TEXT
    );

    CREATE INDEX IF NOT EXISTS idx_filename ON Files(FileName);
    CREATE INDEX IF NOT EXISTS idx_sha256 ON Files(Sha256);
    """;

    cmd.ExecuteNonQuery();
}

    public void SaveSnapshot(IEnumerable<FileRecord> files)
{
    using var conn = new SqliteConnection($"Data Source={_dbPath}");
    conn.Open();

    using var tx = conn.BeginTransaction();
    var cmd = conn.CreateCommand();
    cmd.CommandText =
    """
    INSERT INTO Files (FileName, RelativePath, Size, LastModified, Sha256)
    VALUES ($name, $path, $size, $modified, $sha256)
    """;

    foreach (var file in files)
    {
        cmd.Parameters.Clear();
        cmd.Parameters.AddWithValue("$name", file.FileName);
        cmd.Parameters.AddWithValue("$path", file.RelativePath);
        cmd.Parameters.AddWithValue("$size", file.Size);
        cmd.Parameters.AddWithValue("$modified", file.LastModified);
        cmd.Parameters.AddWithValue("$sha256", file.Sha256 ?? "");  // 新增
        cmd.ExecuteNonQuery();
    }

    tx.Commit();
}

    public List<FileRecord> GetAllFiles()
{
    var result = new List<FileRecord>();

    using var conn = new SqliteConnection($"Data Source={_dbPath}");
    conn.Open();

    var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT * FROM Files";

    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        result.Add(new FileRecord
        {
            FileName = reader.GetString(1),
            RelativePath = reader.GetString(2),
            Size = reader.GetInt64(3),
            LastModified = DateTime.Parse(reader.GetString(4)),
            Sha256 = reader.GetString(5)  // 新增
        });
    }

    return result;
}

   public List<FileRecord> Search(string keyword)
{
    var result = new List<FileRecord>();

    using var conn = new SqliteConnection($"Data Source={_dbPath}");
    conn.Open();

    var cmd = conn.CreateCommand();
    cmd.CommandText =
    """
    SELECT * FROM Files
    WHERE FileName LIKE $q
    LIMIT 500
    """;
    cmd.Parameters.AddWithValue("$q", "%" + keyword + "%");

    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        result.Add(new FileRecord
        {
            FileName = reader.GetString(1),
            RelativePath = reader.GetString(2),
            Size = reader.GetInt64(3),
            LastModified = DateTime.Parse(reader.GetString(4)),
            Sha256 = reader.GetString(5)  // 新增
        });
    }

    return result;
}
}
