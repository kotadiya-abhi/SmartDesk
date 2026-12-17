using Microsoft.EntityFrameworkCore;
using SmartDesk.Application.DTOs;
using SmartDesk.Application.Interfaces;
using SmartDesk.Domain.Constants;
using SmartDesk.Domain.Enums;
using SmartDesk.Infrastructure.Data;

namespace SmartDesk.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardResponse> GetDashboardAsync()
    {
        var tickets = await _db.Tickets
            .Include(t => t.AssignedTo)
            .ToListAsync();

        // ── Overall counts ────────────────────────────────────────
        var response = new DashboardResponse
        {
            TotalTickets      = tickets.Count,
            OpenTickets       = tickets.Count(t => t.Status == TicketStatus.Open),
            InProgressTickets = tickets.Count(t => t.Status == TicketStatus.InProgress),
            ResolvedTickets   = tickets.Count(t => t.Status == TicketStatus.Resolved),
            ClosedTickets     = tickets.Count(t => t.Status == TicketStatus.Closed)
        };

        // ── Average resolution time ───────────────────────────────
        var resolved = tickets.Where(t => t.ResolvedAt.HasValue).ToList();
        if (resolved.Count > 0)
        {
            response.AvgResolutionHours = resolved
                .Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours);
        }

        // ── Tickets by category ───────────────────────────────────
        response.TicketsByCategory = tickets
            .GroupBy(t => t.Category.ToString())
            .Select(g => new CountByLabel { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        // ── Tickets by priority ───────────────────────────────────
        response.TicketsByPriority = tickets
            .GroupBy(t => t.Priority.ToString())
            .Select(g => new CountByLabel { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        // ── Tickets created each day over last 30 days ────────────
        var cutoff = DateTime.UtcNow.AddDays(-30).Date;
        var last30 = tickets.Where(t => t.CreatedAt.Date >= cutoff).ToList();

        // Build a full 30-day map (days with zero tickets still appear)
        var dailyMap = Enumerable.Range(0, 31)
            .ToDictionary(
                i => DateTime.UtcNow.AddDays(-30 + i).Date,
                _ => 0);

        foreach (var t in last30)
        {
            var day = t.CreatedAt.Date;
            if (dailyMap.ContainsKey(day))
                dailyMap[day]++;
        }

        response.TicketsLast30Days = dailyMap
            .OrderBy(kv => kv.Key)
            .Select(kv => new DailyCount
            {
                Date  = kv.Key.ToString("yyyy-MM-dd"),
                Count = kv.Value
            })
            .ToList();

        // ── Agent performance ─────────────────────────────────────
        var agents = await _db.Users
            .Where(u => u.Role == Roles.Agent)
            .ToListAsync();

        response.AgentPerformance = agents.Select(agent =>
        {
            var assigned  = tickets.Where(t => t.AssignedToId == agent.Id).ToList();
            var agentResolved = assigned.Where(t => t.ResolvedAt.HasValue).ToList();

            double avgHours = agentResolved.Count > 0
                ? agentResolved.Average(t =>
                    (t.ResolvedAt!.Value - t.CreatedAt).TotalHours)
                : 0;

            return new AgentStats
            {
                AgentName          = agent.FullName,
                TotalAssigned      = assigned.Count,
                Resolved           = agentResolved.Count,
                AvgResolutionHours = Math.Round(avgHours, 1)
            };
        })
        .OrderByDescending(a => a.TotalAssigned)
        .ToList();

        return response;
    }
}
