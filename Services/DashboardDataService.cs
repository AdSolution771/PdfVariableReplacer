using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace PdfVariableReplacer.Services
{
    public class DashboardDataService
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        public DashboardDataService(IConfiguration configuration)
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dashboard.db");
            _connectionString = $"Data Source={_dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            
            var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../Data/dashboard_init.sql");
            
            string sql;
            if (File.Exists(scriptPath))
            {
                sql = File.ReadAllText(scriptPath);
            }
            else
                sql = @"
            CREATE TABLE IF NOT EXISTS ChartData (Id INTEGER PRIMARY KEY AUTOINCREMENT, Category TEXT NOT NULL, Label TEXT NOT NULL, Value REAL NOT NULL);
            CREATE TABLE IF NOT EXISTS Tickets (Id INTEGER PRIMARY KEY, Title TEXT NOT NULL, Status TEXT NOT NULL, StatusClass TEXT NOT NULL, AssignedTo TEXT NOT NULL);
            
            CREATE TABLE IF NOT EXISTS SavedQueries (Id TEXT PRIMARY KEY, Name TEXT NOT NULL, GeneratedQuery TEXT NOT NULL, ModelJson TEXT NOT NULL, CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP);
            CREATE TABLE IF NOT EXISTS Dashboards (Id TEXT PRIMARY KEY, Name TEXT NOT NULL, IsActive INTEGER DEFAULT 0);
            CREATE TABLE IF NOT EXISTS DashboardWidgets (
                Id TEXT PRIMARY KEY, DashboardId TEXT NOT NULL, Title TEXT NOT NULL, Type TEXT NOT NULL, 
                Width INTEGER NOT NULL, Height INTEGER NOT NULL, DataSourceType TEXT NOT NULL, 
                DataQuery TEXT, Settings TEXT, SavedQueryId TEXT, OrderIndex INTEGER DEFAULT 0,
                FOREIGN KEY(DashboardId) REFERENCES Dashboards(Id) ON DELETE CASCADE
            );

            INSERT INTO ChartData (Category, Label, Value) SELECT 'Sales', 'Completed', 15.0 WHERE NOT EXISTS (SELECT 1 FROM ChartData);
            INSERT INTO ChartData (Category, Label, Value) SELECT 'Sales', 'In Progress', 22.0 WHERE NOT EXISTS (SELECT 1 FROM ChartData WHERE Value = 22.0);
            INSERT INTO ChartData (Category, Label, Value) SELECT 'Sales', 'Pending', 8.0 WHERE NOT EXISTS (SELECT 1 FROM ChartData WHERE Value = 8.0);
            
            INSERT INTO Dashboards (Id, Name, IsActive) 
            SELECT 'default', 'Default Dashboard', 1
            WHERE NOT EXISTS (SELECT 1 FROM Dashboards);
        ";
            connection.Execute(sql);
        }

        private IDbConnection GetConnection() => new SqliteConnection(_connectionString);

        public async Task<List<ChartDataPoint>> GetRealChartData(string query, string dataSourceType = "", string settingsJson = "")
        {
            try 
            {
                if (!string.IsNullOrWhiteSpace(query) && query != "{}")
                {
                    var trimmed = query.Trim();
                    
                    // Handle QueryBuilder type or SELECT queries
                    if (dataSourceType == "QueryBuilder" || trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
                    {
                        using var db = GetConnection();
                        var result = (await db.QueryAsync(query)).ToList();
                        var chartData = new List<ChartDataPoint>();

                        foreach (IDictionary<string, object> row in result)
                        {
                            if (row.Count >= 1)
                            {
                                var keys = row.Keys.ToList();
                                var values = row.Values.ToList();
                                
                                string label;
                                double value = 0;

                                if (row.Count >= 2)
                                {
                                    label = values[0]?.ToString() ?? "Unknown";
                                    value = ParseDouble(values[1]);
                                }
                                else
                                {
                                    // Single column result (e.g. COUNT(*))
                                    label = keys[0] ?? "Result";
                                    value = ParseDouble(values[0]);
                                }

                                chartData.Add(new ChartDataPoint(label, value));
                            }
                        }
                        return chartData;
                    }
                    
                    if (trimmed.StartsWith("["))
                        return JsonSerializer.Deserialize<List<ChartDataPoint>>(query) ?? GetDefaultChart();
                    
                    // Legacy support
                    if (trimmed.Equals("usp_GetChartData", StringComparison.OrdinalIgnoreCase))
                    {
                         using var connection = GetConnection();
                         return (await connection.QueryAsync<ChartDataPoint>("SELECT Label, Value FROM ChartData WHERE Category = 'Sales'")).ToList();
                    }
                }
            }
            catch { }

            return GetDefaultChart();
        }

        private double ParseDouble(object? val)
        {
            if (val == null) return 0;
            if (val is double d) return d;
            if (val is long l) return (double)l;
            if (val is int i) return (double)i;
            if (val is decimal dec) return (double)dec;
            if (double.TryParse(val.ToString(), out var parsed)) return parsed;
            return 0;
        }

        private List<ChartDataPoint> GetDefaultChart() => new List<ChartDataPoint>
        {
            new("Completed", 12),
            new("In Progress", 19),
            new("Pending", 3)
        };

        public async Task<List<TicketData>> GetRealTickets(string query, string dataSourceType = "", string settingsJson = "")
        {
            try 
            {
                if (!string.IsNullOrWhiteSpace(query) && query != "{}")
                {
                    var trimmed = query.Trim();
                    
                    if (trimmed.StartsWith("["))
                        return JsonSerializer.Deserialize<List<TicketData>>(query) ?? GetDefaultTickets();

                    using var db = GetConnection();

                    if (trimmed.Equals("usp_GetRecentTickets", StringComparison.OrdinalIgnoreCase))
                    {
                        return (await db.QueryAsync<TicketData>("SELECT * FROM Tickets")).ToList();
                    }

                    if (trimmed.Contains("SELECT", StringComparison.OrdinalIgnoreCase))
                    {
                        return (await db.QueryAsync<TicketData>(query)).ToList();
                    }
                }
            }
            catch { }

            return GetDefaultTickets();
        }

        private List<TicketData> GetDefaultTickets() => new List<TicketData>
        {
            new(101, "Fix navigation bug", "In Progress", "bg-warning text-dark", "Alice"),
            new(102, "Implement dashboard", "Active", "bg-primary text-white", "Bob"),
            new(103, "Update dependencies", "Resolved", "bg-success text-white", "Charlie"),
            new(104, "Code review: PR 45", "Pending", "bg-secondary text-white", "Alice")
        };

        public async Task<MultiChartData> GetMultiChartData(string query, string dataSourceType = "", string settingsJson = "")
        {
            var singleSeries = await GetRealChartData(query, dataSourceType, settingsJson);
            return new MultiChartData
            {
                Labels = singleSeries.Select(d => d.Label).ToArray(),
                Datasets = new List<ChartDataset>
                {
                    new ChartDataset
                    {
                        Label = "Value",
                        Data = singleSeries.Select(d => d.Value).ToArray()
                    }
                }
            };
        }

        public async Task<StatsData> GetRealStats(string query, string dataSourceType = "", string settingsJson = "")
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(query) && query != "{}")
                {
                    using var db = GetConnection();
                    var val = await db.ExecuteScalarAsync<double?>(query);
                    return new StatsData(val ?? 0, "Current Value");
                }
            }
            catch { }
            return new StatsData(1234, "Sample Stat", "bi-graph-up");
        }

        public async Task<string> GetRealText(string query, string dataSourceType = "", string settingsJson = "")
        {
            try 
            {
                if (!string.IsNullOrWhiteSpace(query) && query != "{}")
                {
                    var trimmed = query.Trim();
                    if (!trimmed.StartsWith("["))
                    {
                         if (trimmed.Contains("SELECT", StringComparison.OrdinalIgnoreCase))
                         {
                             using var db = GetConnection();
                             return await db.ExecuteScalarAsync<string>(query) ?? "No data";
                         }
                         return query;
                    }
                }
            }
            catch { }
            return "Click edit to add content to this text widget.";
        }
    }

    public record ChartDataPoint(string Label, double Value);
    public record TicketData(int Id, string Title, string Status, string StatusClass, string User);
    public record StatsData(double Value, string Label, string Icon = "bi-bar-chart", string ValueColor = "#0d6efd", string LabelColor = "#6c757d", string IconColor = "#0d6efd");

    public class MultiChartData
    {
        public string[] Labels { get; set; } = Array.Empty<string>();
        public List<ChartDataset> Datasets { get; set; } = new();
    }

    public class ChartDataset
    {
        public string Label { get; set; } = "";
        public double[] Data { get; set; } = Array.Empty<double>();
        public string? BackgroundColor { get; set; }
        public string? BorderColor { get; set; }
    }
}
