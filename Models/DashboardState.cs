using System;
using System.Collections.Generic;

namespace PdfVariableReplacer.Models
{
    public class DashboardState
    {
        public List<DashboardConfig> Dashboards { get; set; } = new();
        public string ActiveDashboardId { get; set; } = "";
    }

    public class DashboardConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "New Dashboard";
        public List<WidgetConfig> Widgets { get; set; } = new();
    }

    public class WidgetConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "New Widget";
        public string Type { get; set; } = "Text"; // Text, PieChart, BarChart, Ticket, Code
        public int Width { get; set; } = 1; // 1 to 4
        public int Height { get; set; } = 1; // 1 to 4
        public string DataSourceType { get; set; } = "JSON"; // JSON, DB, SP, API, Custom
        public string DataQuery { get; set; } = "{}";
        public string Settings { get; set; } = "{}";
        public string SavedQueryId { get; set; } = ""; // Link to a SavedQuery
    }
}
