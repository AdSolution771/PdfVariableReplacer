using PdfVariableReplacer.Models;
using System.Collections.Generic;
using System.Linq;

namespace PdfVariableReplacer.Services
{
    public class DashboardPersistenceService
    {
        public DashboardState State { get; private set; } = new();

        public DashboardPersistenceService()
        {
            // Initialize with one default dashboard
            AddDashboard("Default Dashboard");
        }

        public void AddDashboard(string name)
        {
            var config = new DashboardConfig { Name = name };
            State.Dashboards.Add(config);
            if (string.IsNullOrEmpty(State.ActiveDashboardId))
            {
                State.ActiveDashboardId = config.Id;
            }
        }

        public DashboardConfig GetActiveDashboard()
        {
            return State.Dashboards.FirstOrDefault(d => d.Id == State.ActiveDashboardId) 
                   ?? State.Dashboards.FirstOrDefault() 
                   ?? new DashboardConfig();
        }

        public void SetActiveDashboard(string id)
        {
            State.ActiveDashboardId = id;
        }

        public void DeleteDashboard(string id)
        {
            var dashboard = State.Dashboards.FirstOrDefault(d => d.Id == id);
            if (dashboard != null)
            {
                State.Dashboards.Remove(dashboard);
                if (State.ActiveDashboardId == id)
                {
                    State.ActiveDashboardId = State.Dashboards.FirstOrDefault()?.Id ?? "";
                }
            }
        }
    }
}
