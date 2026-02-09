using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using PdfVariableReplacer.Models;
using Microsoft.Data.Sqlite;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace PdfVariableReplacer.Services
{
    public class SavedQueryService
    {
        private readonly string _connectionString;

        public SavedQueryService(IConfiguration configuration)
        {
            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dashboard.db");
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = GetConnection();
            connection.Open();
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS SavedQueries (Id TEXT PRIMARY KEY, Name TEXT NOT NULL, GeneratedQuery TEXT NOT NULL, ModelJson TEXT NOT NULL, CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP);
                CREATE TABLE IF NOT EXISTS Dashboards (Id TEXT PRIMARY KEY, Name TEXT NOT NULL, IsActive INTEGER DEFAULT 0);
                CREATE TABLE IF NOT EXISTS DashboardWidgets (
                    Id TEXT PRIMARY KEY, DashboardId TEXT NOT NULL, Title TEXT NOT NULL, Type TEXT NOT NULL, 
                    Width INTEGER NOT NULL, Height INTEGER NOT NULL, DataSourceType TEXT NOT NULL, 
                    DataQuery TEXT, Settings TEXT, SavedQueryId TEXT, OrderIndex INTEGER DEFAULT 0,
                    FOREIGN KEY(DashboardId) REFERENCES Dashboards(Id) ON DELETE CASCADE
                );
            ");
        }

        private SqliteConnection GetConnection() => new(_connectionString);

        public async Task<List<SavedQuery>> GetQueriesAsync()
        {
            using var db = GetConnection();
            var sql = "SELECT * FROM SavedQueries ORDER BY CreatedAt DESC";
            var rows = await db.QueryAsync(sql);
            
            return rows.Select(r => new SavedQuery
            {
                Id = r.Id,
                Name = r.Name,
                GeneratedQuery = r.GeneratedQuery,
                CreatedAt = DateTime.Parse(r.CreatedAt.ToString()),
                Model = JsonSerializer.Deserialize<QueryBuilderModel>(r.ModelJson.ToString()) ?? new QueryBuilderModel()
            }).ToList();
        }

        public async Task<SavedQuery?> GetQueryAsync(string id)
        {
            using var db = GetConnection();
            var sql = "SELECT * FROM SavedQueries WHERE Id = @Id";
            var r = await db.QueryFirstOrDefaultAsync(sql, new { Id = id });
            
            if (r == null) return null;

            return new SavedQuery
            {
                Id = r.Id,
                Name = r.Name,
                GeneratedQuery = r.GeneratedQuery,
                CreatedAt = DateTime.Parse(r.CreatedAt.ToString()),
                Model = JsonSerializer.Deserialize<QueryBuilderModel>(r.ModelJson.ToString()) ?? new QueryBuilderModel()
            };
        }

        public async Task SaveQueryAsync(SavedQuery query)
        {
            using var db = GetConnection();
            var modelJson = JsonSerializer.Serialize(query.Model);
            
            var sql = @"
                INSERT INTO SavedQueries (Id, Name, GeneratedQuery, ModelJson, CreatedAt)
                VALUES (@Id, @Name, @GeneratedQuery, @ModelJson, @CreatedAt)
                ON CONFLICT(Id) DO UPDATE SET
                    Name = excluded.Name,
                    GeneratedQuery = excluded.GeneratedQuery,
                    ModelJson = excluded.ModelJson,
                    CreatedAt = excluded.CreatedAt";

            await db.ExecuteAsync(sql, new 
            { 
                query.Id, 
                query.Name, 
                query.GeneratedQuery, 
                ModelJson = modelJson,
                CreatedAt = DateTime.Now 
            });
        }

        public async Task DeleteQueryAsync(string id)
        {
            using var db = GetConnection();
            await db.ExecuteAsync("DELETE FROM SavedQueries WHERE Id = @Id", new { Id = id });
        }
    }
}
