using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Amazon.S3;
using CsvHelper;
using Microsoft.Data.SqlClient;
using S3Consumer.Models;

namespace S3Consumer.Services;

public class FileProcessor(IAmazonS3 s3, IConfiguration config)
{
    private const int BatchSize = 5000;

    public async Task ProcessAsync(S3Detail detail, CancellationToken ct)
    {
        var path = Path.GetTempFileName();
        try
        {
            // 1. Download from S3
            using (var obj = await s3.GetObjectAsync(detail.Bucket.Name, detail.Object.Key, ct))
            await using (var file = File.Create(path))
                await obj.ResponseStream.CopyToAsync(file, ct);

            // 2. Insert into SQL Server in one transaction
            await SaveAsync(path, detail, ct);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private async Task SaveAsync(string path, S3Detail detail, CancellationToken ct)
    {
        var fileId = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{detail.Bucket.Name}/{detail.Object.Key}/{detail.Object.Sequencer}"));

        await using var conn = new SqlConnection(config.GetConnectionString("Default"));
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);

        // SQS can deliver twice, so record each upload once.
        await using (var cmd = new SqlCommand(
            "INSERT INTO dbo.ProcessedFiles (FileId, ObjectKey) VALUES (@id, @key)", conn, tx))
        {
            cmd.Parameters.Add("@id", SqlDbType.Binary, 32).Value = fileId;
            cmd.Parameters.Add("@key", SqlDbType.NVarChar, 1024).Value = detail.Object.Key;
            try { await cmd.ExecuteNonQueryAsync(ct); }
            catch (SqlException ex) when (ex.Number is 2627 or 2601) { return; }
        }

        using var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.CheckConstraints, tx)
        {
            DestinationTableName = "dbo.Customers"
        };
        var table = new DataTable();
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Amount", typeof(decimal));
        foreach (DataColumn c in table.Columns)
            bulk.ColumnMappings.Add(c.ColumnName, c.ColumnName);

        using var reader = new StreamReader(path);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            table.Rows.Add(
                csv.GetField("Name"),
                csv.GetField("Email"),
                csv.GetField<decimal>("Amount"));

            if (table.Rows.Count == BatchSize)
            {
                await bulk.WriteToServerAsync(table, ct);
                table.Clear();
            }
        }
        if (table.Rows.Count > 0)
            await bulk.WriteToServerAsync(table, ct);

        await tx.CommitAsync(ct);
    }
}
