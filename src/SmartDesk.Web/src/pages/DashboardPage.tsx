import { useEffect, useState } from 'react';
import api from '../api/axios';
import type { DashboardData } from '../types';
import toast from 'react-hot-toast';
import AddAgentForm from '../components/AddAgentForm';

interface StatCardProps {
  label: string;
  value: number | string;
  icon: React.ReactNode;
  color: string;
  bg: string;
}

function StatCard({ label, value, icon, color, bg }: StatCardProps) {
  return (
    <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5 flex items-center gap-4">
      <div className={`w-11 h-11 rounded-xl flex items-center justify-center flex-shrink-0 ${bg}`}>
        <span className={color}>{icon}</span>
      </div>
      <div>
        <p className="text-xs font-medium text-gray-500 uppercase tracking-wider">{label}</p>
        <p className="text-2xl font-bold text-gray-900 mt-0.5">{value}</p>
      </div>
    </div>
  );
}

export default function DashboardPage() {
  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [autoAssign, setAutoAssign] = useState(false);
  const [toggling, setToggling] = useState(false);
  const [lastRefreshed, setLastRefreshed] = useState<Date>(new Date());

  const fetchDashboard = () =>
    api.get('/reports/dashboard')
      .then(r => { setData(r.data); setLastRefreshed(new Date()); })
      .catch(() => toast.error('Failed to load dashboard'))
      .finally(() => setLoading(false));

  useEffect(() => {
    fetchDashboard();
    api.get('/settings/auto-assign')
      .then(r => setAutoAssign(r.data.enabled))
      .catch(() => {});

    // Auto-refresh stats every 30 seconds
    const interval = setInterval(fetchDashboard, 30_000);
    return () => clearInterval(interval);
  }, []);

  const handleAutoAssignToggle = async () => {
    setToggling(true);
    try {
      const { data: res } = await api.put('/settings/auto-assign', { enabled: !autoAssign });
      setAutoAssign(res.enabled);
      toast.success(res.enabled ? 'Auto-assign turned ON' : 'Auto-assign turned OFF');
    } catch {
      toast.error('Failed to update setting');
    } finally {
      setToggling(false);
    }
  };

  if (loading) return (
    <div className="p-6 flex items-center justify-center min-h-64">
      <div className="flex items-center gap-2 text-gray-400">
        <svg className="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
        </svg>
        Loading dashboard…
      </div>
    </div>
  );
  if (!data) return null;

  const maxDaily = Math.max(...data.ticketsLast30Days.map(d => d.count), 1);

  return (
    <div className="p-6 max-w-6xl mx-auto space-y-6">
      <div className="flex items-start justify-between">
        <div>
          <h1 className="text-xl font-bold text-gray-900">Admin Dashboard</h1>
          <p className="text-sm text-gray-500 mt-0.5">
            Overview of all support tickets and agent performance
            <span className="ml-2 text-xs text-gray-400">
              · refreshes every 30s · last updated {lastRefreshed.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
            </span>
          </p>
        </div>

        {/* Auto-assign toggle */}
        <div className="bg-white border border-gray-200 rounded-2xl shadow-sm px-5 py-4 flex items-center gap-4 min-w-[260px]">
          <div className="flex-1">
            <p className="text-sm font-semibold text-gray-800">Auto-Assign Tickets</p>
            <p className="text-xs text-gray-500 mt-0.5">
              {autoAssign
                ? 'New tickets auto-assigned to agents'
                : 'New tickets start unassigned'}
            </p>
          </div>
          <button
            onClick={handleAutoAssignToggle}
            disabled={toggling}
            className={`relative inline-flex h-6 w-11 flex-shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-none disabled:opacity-50 ${
              autoAssign ? 'bg-indigo-600' : 'bg-gray-300'
            }`}
            role="switch"
            aria-checked={autoAssign}
          >
            <span
              className={`pointer-events-none inline-block h-5 w-5 rounded-full bg-white shadow transform transition-transform duration-200 ease-in-out ${
                autoAssign ? 'translate-x-5' : 'translate-x-0'
              }`}
            />
          </button>
        </div>
      </div>

      {/* Stats row */}
      <div className="grid grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-4">
        <StatCard
          label="Total"
          value={data.totalTickets}
          bg="bg-gray-100"
          color="text-gray-700"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" /></svg>}
        />
        <StatCard
          label="Open"
          value={data.openTickets}
          bg="bg-blue-100"
          color="text-blue-700"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" /></svg>}
        />
        <StatCard
          label="In Progress"
          value={data.inProgressTickets}
          bg="bg-amber-100"
          color="text-amber-700"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M13 10V3L4 14h7v7l9-11h-7z" /></svg>}
        />
        <StatCard
          label="Resolved"
          value={data.resolvedTickets}
          bg="bg-emerald-100"
          color="text-emerald-700"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" /></svg>}
        />
        <StatCard
          label="Closed"
          value={data.closedTickets}
          bg="bg-gray-100"
          color="text-gray-500"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" /></svg>}
        />
        <StatCard
          label="Avg Resolution"
          value={`${data.avgResolutionHours.toFixed(1)}h`}
          bg="bg-purple-100"
          color="text-purple-700"
          icon={<svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path strokeLinecap="round" strokeLinejoin="round" d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" /></svg>}
        />
      </div>

      {/* Category + Priority */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
        <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
          <h2 className="font-semibold text-gray-800 mb-4 flex items-center gap-2">
            <span className="w-2 h-2 bg-indigo-500 rounded-full inline-block" />
            By Category
          </h2>
          <div className="space-y-3">
            {data.ticketsByCategory.map(item => {
              const pct = data.totalTickets > 0 ? (item.count / data.totalTickets) * 100 : 0;
              const icons: Record<string, string> = { Bug: '🐛', Billing: '💳', Feature: '✨', Access: '🔑' };
              return (
                <div key={item.label}>
                  <div className="flex items-center justify-between text-sm mb-1.5">
                    <span className="text-gray-600 flex items-center gap-1.5">
                      <span>{icons[item.label] ?? '📋'}</span>
                      {item.label}
                    </span>
                    <div className="flex items-center gap-2">
                      <span className="text-gray-400 text-xs">{pct.toFixed(0)}%</span>
                      <span className="font-semibold text-gray-800 w-6 text-right">{item.count}</span>
                    </div>
                  </div>
                  <div className="h-2 bg-gray-100 rounded-full overflow-hidden">
                    <div
                      className="h-full bg-indigo-500 rounded-full transition-all duration-500"
                      style={{ width: `${pct}%` }}
                    />
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
          <h2 className="font-semibold text-gray-800 mb-4 flex items-center gap-2">
            <span className="w-2 h-2 bg-red-500 rounded-full inline-block" />
            By Priority
          </h2>
          <div className="space-y-3">
            {data.ticketsByPriority.map(item => {
              const pct = data.totalTickets > 0 ? (item.count / data.totalTickets) * 100 : 0;
              const barColors: Record<string, string> = {
                High: 'bg-red-500', Medium: 'bg-orange-400', Low: 'bg-gray-400',
              };
              const badges: Record<string, string> = {
                High: 'text-red-700 bg-red-50',
                Medium: 'text-orange-700 bg-orange-50',
                Low: 'text-gray-600 bg-gray-100',
              };
              return (
                <div key={item.label}>
                  <div className="flex items-center justify-between text-sm mb-1.5">
                    <span className={`px-2.5 py-0.5 rounded-full text-xs font-medium ${badges[item.label] ?? 'bg-gray-100 text-gray-600'}`}>
                      {item.label}
                    </span>
                    <div className="flex items-center gap-2">
                      <span className="text-gray-400 text-xs">{pct.toFixed(0)}%</span>
                      <span className="font-semibold text-gray-800 w-6 text-right">{item.count}</span>
                    </div>
                  </div>
                  <div className="h-2 bg-gray-100 rounded-full overflow-hidden">
                    <div
                      className={`h-full rounded-full transition-all duration-500 ${barColors[item.label] ?? 'bg-gray-400'}`}
                      style={{ width: `${pct}%` }}
                    />
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* 30-day chart */}
      <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
        <h2 className="font-semibold text-gray-800 mb-5 flex items-center gap-2">
          <span className="w-2 h-2 bg-blue-500 rounded-full inline-block" />
          Tickets Last 30 Days
        </h2>
        <div className="flex items-end gap-0.5 h-28 px-1">
          {data.ticketsLast30Days.map((d) => (
            <div key={d.date} title={`${d.date}: ${d.count} tickets`}
              className="flex-1 flex flex-col items-center justify-end group cursor-pointer">
              <div
                className={`w-full rounded-t transition-all duration-200 ${
                  d.count > 0
                    ? 'bg-indigo-400 group-hover:bg-indigo-600'
                    : 'bg-gray-100'
                }`}
                style={{
                  height: d.count > 0 ? `${Math.max((d.count / maxDaily) * 100, 8)}px` : '4px',
                }}
              />
            </div>
          ))}
        </div>
        <div className="flex justify-between text-xs text-gray-400 mt-2 px-1">
          <span>{data.ticketsLast30Days[0]?.date}</span>
          <span>{data.ticketsLast30Days[data.ticketsLast30Days.length - 1]?.date}</span>
        </div>
      </div>

      <AddAgentForm onCreated={fetchDashboard} />

      {/* Agent performance */}
      <div className="bg-white rounded-2xl border border-gray-200 shadow-sm overflow-hidden">
        <div className="px-5 py-4 border-b border-gray-100 flex items-center gap-2">
          <span className="w-2 h-2 bg-purple-500 rounded-full inline-block" />
          <h2 className="font-semibold text-gray-800">Agent Performance</h2>
        </div>
        {data.agentPerformance.length === 0 ? (
          <div className="p-8 text-center text-gray-400">
            <div className="text-3xl mb-2">👥</div>
            <p className="text-sm">No agent activity yet.</p>
          </div>
        ) : (
          <table className="w-full text-sm">
            <thead className="bg-gray-50/80 border-b border-gray-100">
              <tr>
                <th className="px-5 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Agent</th>
                <th className="px-5 py-3 text-right text-xs font-semibold text-gray-500 uppercase tracking-wider">Assigned</th>
                <th className="px-5 py-3 text-right text-xs font-semibold text-gray-500 uppercase tracking-wider">Resolved</th>
                <th className="px-5 py-3 text-right text-xs font-semibold text-gray-500 uppercase tracking-wider">Avg Time</th>
                <th className="px-5 py-3 text-right text-xs font-semibold text-gray-500 uppercase tracking-wider">Rate</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {data.agentPerformance.map(a => {
                const rate = a.totalAssigned > 0 ? Math.round((a.resolved / a.totalAssigned) * 100) : 0;
                const initials = a.agentName.split(' ').map((w: string) => w[0]).join('').toUpperCase().slice(0, 2);
                return (
                  <tr key={a.agentName} className="hover:bg-indigo-50/30 transition-colors">
                    <td className="px-5 py-3.5">
                      <div className="flex items-center gap-2.5">
                        <div className="w-7 h-7 bg-indigo-100 text-indigo-700 rounded-full flex items-center justify-center text-xs font-bold">
                          {initials}
                        </div>
                        <span className="font-medium text-gray-800">{a.agentName}</span>
                      </div>
                    </td>
                    <td className="px-5 py-3.5 text-right text-gray-600 font-medium">{a.totalAssigned}</td>
                    <td className="px-5 py-3.5 text-right">
                      <span className="text-emerald-600 font-semibold">{a.resolved}</span>
                    </td>
                    <td className="px-5 py-3.5 text-right text-gray-500">{a.avgResolutionHours}h</td>
                    <td className="px-5 py-3.5 text-right">
                      <div className="flex items-center justify-end gap-2">
                        <div className="w-16 h-1.5 bg-gray-100 rounded-full overflow-hidden">
                          <div
                            className="h-full bg-emerald-500 rounded-full"
                            style={{ width: `${rate}%` }}
                          />
                        </div>
                        <span className="text-xs font-medium text-gray-600 w-9 text-right">{rate}%</span>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
