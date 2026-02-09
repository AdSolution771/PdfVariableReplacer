using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using PdfVariableReplacer.Models;

namespace PdfVariableReplacer.Services
{
    public class QueryBuilderService
    {
        private readonly string _connectionString;
        private readonly Dictionary<string, List<ColumnMetadata>> _tableMetadata;

        public QueryBuilderService(string connectionString)
        {
            _connectionString = connectionString;
            _tableMetadata = InitializeTableMetadata();
        }

        private Dictionary<string, List<ColumnMetadata>> InitializeTableMetadata()
        {
            return new Dictionary<string, List<ColumnMetadata>>
            {
                ["Warranty"] = new List<ColumnMetadata>
                {
                    new() { Name = "Id", DisplayName = "ID", DataType = "INTEGER", IsHidden = true },
                    new() { Name = "ProductName", DisplayName = "Product Name", DataType = "TEXT", IsHidden = false },
                    new() { Name = "CustomerName", DisplayName = "Customer Name", DataType = "TEXT", IsHidden = false },
                    new() { Name = "WarrantyStatus", DisplayName = "Warranty Status", DataType = "TEXT", IsHidden = false },
                    new() { Name = "StartDate", DisplayName = "Start Date", DataType = "TEXT", IsHidden = false },
                    new() { Name = "EndDate", DisplayName = "End Date", DataType = "TEXT", IsHidden = false },
                    new() { Name = "ClaimCount", DisplayName = "Claim Count", DataType = "INTEGER", IsHidden = false },
                    new() { Name = "CreatedBy", DisplayName = "Created By", DataType = "TEXT", IsHidden = true }
                },
                ["Estate"] = new List<ColumnMetadata>
                {
                    new() { Name = "Id", DisplayName = "ID", DataType = "INTEGER", IsHidden = true },
                    new() { Name = "PropertyAddress", DisplayName = "Property Address", DataType = "TEXT", IsHidden = false },
                    new() { Name = "PropertyType", DisplayName = "Property Type", DataType = "TEXT", IsHidden = false },
                    new() { Name = "EstateStatus", DisplayName = "Estate Status", DataType = "TEXT", IsHidden = false },
                    new() { Name = "Price", DisplayName = "Price", DataType = "REAL", IsHidden = false },
                    new() { Name = "AreaSqFt", DisplayName = "Area (Sq Ft)", DataType = "INTEGER", IsHidden = false },
                    new() { Name = "ListingDate", DisplayName = "Listing Date", DataType = "TEXT", IsHidden = false },
                    new() { Name = "AgentName", DisplayName = "Agent Name", DataType = "TEXT", IsHidden = false },
                    new() { Name = "CreatedBy", DisplayName = "Created By", DataType = "TEXT", IsHidden = true }
                }
            };
        }

        public List<string> GetAvailableTables()
        {
            return _tableMetadata.Keys.ToList();
        }

        public List<ColumnMetadata> GetTableColumns(string tableName)
        {
            return _tableMetadata.TryGetValue(tableName, out var columns) 
                ? columns 
                : new List<ColumnMetadata>();
        }

        public List<ColumnMetadata> GetVisibleColumns(string tableName)
        {
            return GetTableColumns(tableName).Where(c => !c.IsHidden).ToList();
        }

        public bool ValidateQuery(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return false;

            var trimmedQuery = query.Trim().ToUpperInvariant();

            // Must start with SELECT
            if (!trimmedQuery.StartsWith("SELECT"))
                return false;

            // Forbidden keywords
            var forbiddenKeywords = new[] { "INSERT", "UPDATE", "DELETE", "DROP", "CREATE", "ALTER", "TRUNCATE", "EXEC", "EXECUTE" };
            foreach (var keyword in forbiddenKeywords)
            {
                if (Regex.IsMatch(trimmedQuery, $@"\b{keyword}\b"))
                    return false;
            }

            return true;
        }

        public string BuildQuery(QueryBuilderModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TableName))
                throw new ArgumentException("Table name is required");

            var sb = new StringBuilder();
            sb.Append("SELECT ");

            // 1. Identify GroupBy columns that are NOT explicitly selected as raw columns
            var autoSelectGroupBy = new List<string>();
            if (model.GroupByColumns != null)
            {
                foreach (var g in model.GroupByColumns)
                {
                    // If not explicitly selected without an aggregate, add it to auto-select
                    if (model.Columns == null || !model.Columns.Any(c => c.ColumnName == g && string.IsNullOrEmpty(c.AggregateFunction)))
                    {
                        autoSelectGroupBy.Add(g);
                    }
                }
            }

            // 2. Build SELECT clause parts
            var finalSelectParts = new List<string>();
            finalSelectParts.AddRange(autoSelectGroupBy);

            if (model.Columns != null && model.Columns.Count > 0)
            {
                foreach (var col in model.Columns)
                {
                    var part = string.IsNullOrWhiteSpace(col.AggregateFunction)
                        ? col.ColumnName
                        : $"{col.AggregateFunction}({col.ColumnName})";

                    if (!string.IsNullOrWhiteSpace(col.Alias))
                        part += $" AS [{col.Alias}]";

                    finalSelectParts.Add(part);
                }
            }

            if (finalSelectParts.Count == 0)
            {
                sb.Append("*");
            }
            else
            {
                sb.Append(string.Join(", ", finalSelectParts));
            }

            // FROM clause
            sb.Append($" FROM {model.TableName}");

            // JOIN clauses
            if (model.JoinTables != null && model.JoinTables.Count > 0)
            {
                foreach (var join in model.JoinTables)
                {
                    if (!string.IsNullOrWhiteSpace(join.TableName))
                    {
                        sb.Append($" {join.JoinType} {join.TableName}");
                        
                        if (!string.IsNullOrWhiteSpace(join.LeftColumn) && !string.IsNullOrWhiteSpace(join.RightColumn))
                        {
                            sb.Append($" ON {join.LeftColumn} = {join.RightColumn}");
                        }
                    }
                }
            }

            // WHERE clause
            if (model.Conditions != null && model.Conditions.Count > 0)
            {
                sb.Append(" WHERE ");
                for (int i = 0; i < model.Conditions.Count; i++)
                {
                    var condition = model.Conditions[i];
                    
                    if (i > 0)
                        sb.Append($" {condition.LogicalOperator} ");

                    var value = condition.Operator == "LIKE"
                        ? $"'%{condition.Value}%'"
                        : IsNumeric(condition.Value) 
                            ? condition.Value 
                            : $"'{condition.Value.Replace("'", "''")}'";

                    sb.Append($"{condition.ColumnName} {condition.Operator} {value}");
                }
            }

            // GROUP BY clause
            if (model.GroupByColumns != null && model.GroupByColumns.Count > 0)
            {
                sb.Append($" GROUP BY {string.Join(", ", model.GroupByColumns)}");
            }

            // ORDER BY clause
            if (!string.IsNullOrWhiteSpace(model.OrderByColumn))
            {
                sb.Append($" ORDER BY {model.OrderByColumn}");
                if (model.OrderDescending)
                    sb.Append(" DESC");
            }

            // LIMIT clause
            if (model.LimitRows.HasValue && model.LimitRows.Value > 0)
            {
                sb.Append($" LIMIT {model.LimitRows.Value}");
            }

            return sb.ToString();
        }

        public List<ColumnMetadata> GetAllColumnsForModel(QueryBuilderModel model)
        {
            var allColumns = new List<ColumnMetadata>();
            
            // Add columns from main table
            if (!string.IsNullOrWhiteSpace(model.TableName))
            {
                var mainColumns = GetVisibleColumns(model.TableName);
                foreach (var col in mainColumns)
                {
                    allColumns.Add(new ColumnMetadata
                    {
                        Name = $"{model.TableName}.{col.Name}",
                        DisplayName = $"{model.TableName}.{col.DisplayName}",
                        DataType = col.DataType,
                        IsHidden = col.IsHidden
                    });
                }
            }
            
            // Add columns from joined tables
            if (model.JoinTables != null)
            {
                foreach (var join in model.JoinTables)
                {
                    if (!string.IsNullOrWhiteSpace(join.TableName))
                    {
                        var joinColumns = GetVisibleColumns(join.TableName);
                        foreach (var col in joinColumns)
                        {
                            allColumns.Add(new ColumnMetadata
                            {
                                Name = $"{join.TableName}.{col.Name}",
                                DisplayName = $"{join.TableName}.{col.DisplayName}",
                                DataType = col.DataType,
                                IsHidden = col.IsHidden
                            });
                        }
                    }
                }
            }
            
            return allColumns;
        }

        public List<string> GetJoinTypes()
        {
            return new List<string> { "LEFT JOIN", "INNER JOIN", "RIGHT JOIN" };
        }

        public async Task<QueryTestResult> TestQuery(string query)
        {
            try
            {
                if (!ValidateQuery(query))
                {
                    return new QueryTestResult
                    {
                        Success = false,
                        Message = "Invalid query. Only SELECT statements are allowed.",
                        GeneratedQuery = query
                    };
                }

                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var result = await connection.QueryAsync(query);
                var rows = result.Select(row => (IDictionary<string, object>)row)
                                .Select(dict => dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value))
                                .ToList();
                
                var rowCount = rows.Count;
                var previewData = rows.Take(50).ToList(); // Limit preview to 50 rows

                return new QueryTestResult
                {
                    Success = true,
                    Message = $"Query executed successfully. Returned {rowCount} row(s). Showing first {previewData.Count}.",
                    RowCount = rowCount,
                    GeneratedQuery = query,
                    Data = previewData
                };
            }
            catch (Exception ex)
            {
                return new QueryTestResult
                {
                    Success = false,
                    Message = $"Query execution failed: {ex.Message}",
                    GeneratedQuery = query
                };
            }
        }

        public async Task<QueryTestResult> TestQueryModel(QueryBuilderModel model)
        {
            try
            {
                var query = BuildQuery(model);
                return await TestQuery(query);
            }
            catch (Exception ex)
            {
                return new QueryTestResult
                {
                    Success = false,
                    Message = $"Failed to build query: {ex.Message}",
                    GeneratedQuery = ""
                };
            }
        }

        public async Task<List<Dictionary<string, object>>> ExecuteQuery(string query)
        {
            if (!ValidateQuery(query))
                throw new InvalidOperationException("Invalid query. Only SELECT statements are allowed.");

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            var result = await connection.QueryAsync(query);
            return result.Select(row => (IDictionary<string, object>)row)
                        .Select(dict => dict.ToDictionary(kvp => kvp.Key, kvp => kvp.Value))
                        .ToList();
        }

        private bool IsNumeric(string value)
        {
            return double.TryParse(value, out _);
        }

        public List<string> GetAggregateFunctions()
        {
            return new List<string> { "COUNT", "AVG", "SUM", "MIN", "MAX" };
        }

        public List<string> GetOperators()
        {
            return new List<string> { "=", "!=", ">", "<", ">=", "<=", "LIKE" };
        }
    }
}
