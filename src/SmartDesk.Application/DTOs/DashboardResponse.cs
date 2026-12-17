namespace SmartDesk.Application.DTOs;

public class DashboardResponse
{
    // Overall ticket counts
    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }
    public int InProgressTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }

    // Average resolution time in hours
    public double AvgResolutionHours { get; set; }

    // Breakdown charts
    public List<CountByLabel> TicketsByCategory { get; set; } = [];
    public List<CountByLabel> TicketsByPriority { get; set; } = [];

    // Tickets created per day for the last 30 days
    public List<DailyCount> TicketsLast30Days { get; set; } = [];

    // Per-agent performance table
    public List<AgentStats> AgentPerformance { get; set; } = [];
}

public class CountByLabel
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DailyCount
{
    public string Date { get; set; } = string.Empty;  // "2026-12-17"
    public int Count { get; set; }
}

public class AgentStats
{
    public string AgentName { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int Resolved { get; set; }
    public double AvgResolutionHours { get; set; }
}
