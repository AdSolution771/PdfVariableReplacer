using PdfVariableReplacer.Models;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using Dapper;
using Microsoft.Extensions.Configuration;
using System.IO;
using System;
using System.Threading.Tasks;

namespace PdfVariableReplacer.Services
{
    public class DashboardPersistenceService
    {
        private readonly string _connectionString;

        public DashboardPersistenceService(IConfiguration configuration)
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
                
                INSERT INTO Dashboards (Id, Name, IsActive) 
                SELECT 'default', 'Default Dashboard', 1
                WHERE NOT EXISTS (SELECT 1 FROM Dashboards);
            ");
        }

        private SqliteConnection GetConnection() => new(_connectionString);

        public async Task<DashboardConfig> GetActiveDashboardAsync()
        {
            using var db = GetConnection();
            
            // Get active or first dashboard
            var dashboard = await db.QueryFirstOrDefaultAsync<DashboardConfig>(
                "SELECT Id, Name FROM Dashboards WHERE IsActive = 1") 
                ?? await db.QueryFirstOrDefaultAsync<DashboardConfig>(
                "SELECT Id, Name FROM Dashboards LIMIT 1");

            if (dashboard == null)
            {
                dashboard = new DashboardConfig { Id = "default", Name = "Default Dashboard" };
                await db.ExecuteAsync("INSERT INTO Dashboards (Id, Name, IsActive) VALUES (@Id, @Name, 1)", dashboard);
            }

            // Load widgets
            var widgets = await db.QueryAsync<WidgetConfig>(
                "SELECT * FROM DashboardWidgets WHERE DashboardId = @DashboardId ORDER BY OrderIndex",
                new { DashboardId = dashboard.Id });
                
            dashboard.Widgets = widgets.ToList();
            return dashboard;
        }

        public async Task SaveDashboardAsync(DashboardConfig dashboard)
        {
            using var db = GetConnection();
            db.Open();
            using var transaction = db.BeginTransaction();
            try
            {
                // Update dashboard name
                await db.ExecuteAsync(
                    "UPDATE Dashboards SET Name = @Name WHERE Id = @Id", 
                    new { dashboard.Name, dashboard.Id }, 
                    transaction);

                // Clear and re-insert widgets (simplest way to persist state)
                await db.ExecuteAsync(
                    "DELETE FROM DashboardWidgets WHERE DashboardId = @DashboardId", 
                    new { DashboardId = dashboard.Id }, 
                    transaction);

                for (int i = 0; i < dashboard.Widgets.Count; i++)
                {
                    var w = dashboard.Widgets[i];
                    await db.ExecuteAsync(@"
                        INSERT INTO DashboardWidgets (Id, DashboardId, Title, Type, Width, Height, DataSourceType, DataQuery, Settings, SavedQueryId, OrderIndex)
                        VALUES (@Id, @DashboardId, @Title, @Type, @Width, @Height, @DataSourceType, @DataQuery, @Settings, @SavedQueryId, @OrderIndex)",
                        new { w.Id, DashboardId = dashboard.Id, w.Title, w.Type, w.Width, w.Height, w.DataSourceType, w.DataQuery, w.Settings, w.SavedQueryId, OrderIndex = i },
                        transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task AddDashboardAsync(string name)
        {
            using var db = GetConnection();
            var id = Guid.NewGuid().ToString();
            await db.ExecuteAsync("INSERT INTO Dashboards (Id, Name, IsActive) VALUES (@Id, @Name, 0)", new { Id = id, Name = name });
        }

        public async Task SetActiveDashboardAsync(string id)
        {
            using var db = GetConnection();
            await db.ExecuteAsync("UPDATE Dashboards SET IsActive = 0");
            await db.ExecuteAsync("UPDATE Dashboards SET IsActive = 1 WHERE Id = @Id", new { Id = id });
        }

        public async Task DeleteDashboardAsync(string id)
        {
            using var db = GetConnection();
            await db.ExecuteAsync("DELETE FROM Dashboards WHERE Id = @Id", new { Id = id });
        }

        public async Task<List<DashboardConfig>> GetAllDashboardsAsync()
        {
            using var db = GetConnection();
            var list = await db.QueryAsync<DashboardConfig>("SELECT Id, Name FROM Dashboards");
            return list.ToList();
        }
    }
}
