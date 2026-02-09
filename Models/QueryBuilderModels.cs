using System;
using System.Collections.Generic;

namespace PdfVariableReplacer.Models
{
    public class QueryBuilderModel
    {
        public string SavedQueryId { get; set; } = ""; // Track if this model belongs to a saved query
        public string QueryMode { get; set; } = "SingleTable"; // "SingleTable" or "MultipleTable"
        public string TableName { get; set; } = "";
        public List<JoinTable> JoinTables { get; set; } = new();
        public List<ColumnSelection> Columns { get; set; } = new();
        public List<WhereClause> Conditions { get; set; } = new();
        public List<string> GroupByColumns { get; set; } = new();
        public string OrderByColumn { get; set; } = "";
        public bool OrderDescending { get; set; } = false;
        public int? LimitRows { get; set; }
    }

    public class JoinTable
    {
        public string TableName { get; set; } = "";
        public string JoinType { get; set; } = "LEFT JOIN"; // LEFT JOIN, INNER JOIN, RIGHT JOIN
        public string LeftColumn { get; set; } = ""; // From main table or previous join
        public string RightColumn { get; set; } = ""; // From this table
    }

    public class ColumnSelection
    {
        public string ColumnName { get; set; } = "";
        public string AggregateFunction { get; set; } = ""; // COUNT, AVG, SUM, MIN, MAX, or empty
        public string Alias { get; set; } = "";
    }

    public class WhereClause
    {
        public string ColumnName { get; set; } = "";
        public string Operator { get; set; } = "="; // =, !=, >, <, >=, <=, LIKE, IN
        public string Value { get; set; } = "";
        public string LogicalOperator { get; set; } = "AND"; // AND, OR
    }

    public class ColumnMetadata
    {
        public string Name { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string DataType { get; set; } = "";
        public bool IsHidden { get; set; } = false;
    }

    public class QueryTestResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public int RowCount { get; set; }
        public string GeneratedQuery { get; set; } = "";
        public List<Dictionary<string, object>> Data { get; set; } = new();
    }

    public class SavedQuery
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "";
        public QueryBuilderModel Model { get; set; } = new();
        public string GeneratedQuery { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
