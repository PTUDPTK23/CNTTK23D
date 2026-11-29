using Microsoft.Data.Sqlite;
using System.Text.Json;
sealed class DocumentStore
{
    private readonly string connectionString;
    public DocumentStore(IConfiguration config, IWebHostEnvironment env)
    {
        var path = Path.GetFullPath(config["DatabasePath"] ?? Path.Combine(env.ContentRootPath, "data", "documents.db"));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path, DefaultTimeout = 10 }.ToString();
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL; CREATE TABLE IF NOT EXISTS documents(id TEXT PRIMARY KEY, payload TEXT NOT NULL); CREATE TABLE IF NOT EXISTS outbox(id TEXT PRIMARY KEY, payload TEXT NOT NULL, sent INTEGER NOT NULL DEFAULT 0);";
        command.ExecuteNonQuery();
    }
    private SqliteConnection Open() { var db = new SqliteConnection(connectionString); db.Open(); return db; }
    public DocumentDto[] All()
    {
        using var db = Open(); using var command = db.CreateCommand();
        command.CommandText = "SELECT payload FROM documents";
        using var reader = command.ExecuteReader();
        var result = new List<DocumentDto>();
        while (reader.Read()) result.Add(JsonSerializer.Deserialize<DocumentDto>(reader.GetString(0))!);
        return result.ToArray();
    }
    public DocumentDto? Find(Guid id)
    {
        using var db = Open(); using var command = db.CreateCommand();
        command.CommandText = "SELECT payload FROM documents WHERE id=$id";
        command.Parameters.AddWithValue("$id", id.ToString());
        return command.ExecuteScalar() is string text ? JsonSerializer.Deserialize<DocumentDto>(text) : null;
    }
    public void Save(DocumentDto document)
    {
        using var db = Open(); using var transaction = db.BeginTransaction();
        using var command = db.CreateCommand(); command.Transaction = transaction;
        command.CommandText = "INSERT INTO documents(id,payload) VALUES($id,$payload) ON CONFLICT(id) DO UPDATE SET payload=excluded.payload";
        command.Parameters.AddWithValue("$id", document.Id.ToString());
        command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(document));
        command.ExecuteNonQuery();

        if (document.Status != "Draft")
        {
            var evt = new DocumentEvent(Guid.NewGuid(), document.Id, document.Title, document.Status,
                document.Creator, document.Approver, document.UpdatedAt);
            using var outgoing = db.CreateCommand(); outgoing.Transaction = transaction;
            outgoing.CommandText = "INSERT INTO outbox(id,payload) VALUES($id,$payload)";
            outgoing.Parameters.AddWithValue("$id", evt.EventId.ToString());
            outgoing.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(evt)); outgoing.ExecuteNonQuery();
        }

        transaction.Commit();
    }
    public DocumentEvent[] Pending()
    {
        using var db = Open(); using var command = db.CreateCommand();
        command.CommandText = "SELECT payload FROM outbox WHERE sent=0 ORDER BY rowid LIMIT 50";
        using var reader = command.ExecuteReader(); var result = new List<DocumentEvent>();
        while (reader.Read()) result.Add(JsonSerializer.Deserialize<DocumentEvent>(reader.GetString(0))!);
        return result.ToArray();
    }
    public void MarkSent(Guid id)
    {
        using var db = Open(); using var command = db.CreateCommand();
        command.CommandText = "UPDATE outbox SET sent=1 WHERE id=$id";
        command.Parameters.AddWithValue("$id", id.ToString()); command.ExecuteNonQuery();
    }
}
