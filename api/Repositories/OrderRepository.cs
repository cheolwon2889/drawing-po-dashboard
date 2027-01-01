using Microsoft.Data.Sqlite;
using OrderApi.Models;

namespace OrderApi.Repositories;

public class OrderRepository
{
    private readonly string _connStr;

    public OrderRepository (string dbPath = "orders.db")
    {
        _connStr = $"Data Source={dbPath}";
        InitDb();
    }

    private SqliteConnection OpenConnection() {
        var conn = new SqliteConnection(_connStr);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = On;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    private void InitDb() {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS order_batches (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                title TEXT NOT NULL,
                stage TEXT NOT NULL DEFAULT '접수',
                created_at TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS order_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                batch_id INTEGER NOT NULL,
                name TEXT NOT NULL,
                mat TEXT NOT NULL,
                t REAL NOT NULL,
                w REAL NOT NULL,
                l REAL NOT NULL,
                qty INTEGER NOT NULL,
                vendor TEXT NOT NULL,
                note TEXT NOT NULL,
                FOREIGN KEY (batch_id) REFERENCES order_batches(id) ON DELETE CASCADE
            );
        """;
        cmd.ExecuteNonQuery();
    }

    public OrderBatch Create (CreateBatchRequest req)
    {
        using var conn = OpenConnection();

        using var tx = conn.BeginTransaction();
        try
        {
            var createdAt = DateTime.Now;
            int batchId;
            using (var cmd= conn.CreateCommand())
            {
                cmd.Transaction = tx ;

                cmd.CommandText = """
                    INSERT INTO order_batches (title, stage, created_at)
                    VALUES (@title, '접수', @createdAt);
                    SELECT last_insert_rowid();
                """;
                cmd.Parameters.AddWithValue("@title", req.Title.Trim());
                cmd.Parameters.AddWithValue("@createdAt", createdAt.ToString("O"));
                batchId = Convert.ToInt32(cmd.ExecuteScalar());
            }
            foreach (var item in req.Items)
            {
                using var itemCmd = conn.CreateCommand();
                itemCmd.Transaction = tx;
                itemCmd.CommandText = """
                    INSERT INTO order_items (batch_id, name, mat, t, w, l, qty, vendor, note)
                    VALUES (@batchId, @name, @mat, @t, @w, @l, @qty, @vendor, @note);
                    """;
                itemCmd.Parameters.AddWithValue("@batchId", batchId);
                itemCmd.Parameters.AddWithValue("@name", item.Name);
                itemCmd.Parameters.AddWithValue("@mat", item.Mat);
                itemCmd.Parameters.AddWithValue("@t", item.T);
                itemCmd.Parameters.AddWithValue("@w", item.W);
                itemCmd.Parameters.AddWithValue("@l", item.L);
                itemCmd.Parameters.AddWithValue("@qty", item.Qty);
                itemCmd.Parameters.AddWithValue("@vendor", item.Vendor);
                itemCmd.Parameters.AddWithValue("@note", item.Note);
                itemCmd.ExecuteNonQuery();
            }
            tx.Commit();

             return new OrderBatch
            {
                Id = batchId,
                Title = req.Title.Trim(),
                Stage = "접수",
                CreatedAt = createdAt,
                Items = req.Items
            };
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
    public List<OrderBatch> GetAll(string? vendor = null)
    {
        using var conn = OpenConnection();

        var itemsMap = LoadItemsByBatch(conn);
        var batches = new List<OrderBatch>();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, title, stage, created_at FROM order_batches ORDER BY id DESC;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            batches.Add(new OrderBatch
            {
                Id = id,
                Title = reader.GetString(1),
                Stage = reader.GetString(2),
                CreatedAt = DateTime.Parse(reader.GetString(3)),
                Items = itemsMap.GetValueOrDefault(id) ?? new List<OrderItemDto>()
            });
        }

        if (!string.IsNullOrWhiteSpace(vendor))
        {
            return batches.Where(b => b.Items.Any(i => i.Vendor == vendor)).ToList();
        }
        return batches;
    }

    public OrderBatch? GetById(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id , title, stage, created_at FROM order_batches WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        var itemsMap = LoadItemsByBatch(conn, id);

        return new OrderBatch
        {
            Id = reader.GetInt32(0),
            Title = reader.GetString(1),
            Stage = reader.GetString(2),
            CreatedAt = DateTime.Parse(reader.GetString(3)),
            Items = itemsMap.GetValueOrDefault(id) ?? new List<OrderItemDto>()
        };
    }

    public bool UpdateStage(int id, string stage)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        
        cmd.CommandText = "UPDATE order_batches SET stage = @stage WHERE id = @id;";
        cmd.Parameters.AddWithValue("@stage", stage);
        cmd.Parameters.AddWithValue("@id", id);
        return cmd.ExecuteNonQuery() > 0; // 수정된 행이 1개 이상이면 true, 없는 id면 false
    }

    public bool Delete(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();

        cmd.CommandText = "DELETE FROM order_batches WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);

        return cmd.ExecuteNonQuery() > 0; // DELETE 실행 후 삭제된 행 개수 확인
    }

    private Dictionary<int, List<OrderItemDto>> LoadItemsByBatch(SqliteConnection conn, int? batchId = null)
    {
        var map = new Dictionary<int, List<OrderItemDto>>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT batch_id, name, mat, t, w, l, qty, vendor, note FROM order_items";
        if (batchId is not null)
        {
            cmd.CommandText += " WHERE batch_id = @batchId";
            cmd.Parameters.AddWithValue("@batchId", batchId.Value);
        }
        cmd.CommandText += " ORDER BY id;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var bId = reader.GetInt32(0);
            if (!map.TryGetValue(bId, out var list))
            {
                list = new List<OrderItemDto>();
                map[bId] = list;
            }
            list.Add(new OrderItemDto
            {
                Name = reader.GetString(1),
                Mat = reader.GetString(2),
                T = reader.GetDecimal(3),
                W = reader.GetDecimal(4),
                L = reader.GetDecimal(5),
                Qty = reader.GetInt32(6),
                Vendor = reader.GetString(7),
                Note = reader.GetString(8)
            });
        }
        return map;
    }
}

