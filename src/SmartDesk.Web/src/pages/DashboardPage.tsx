import { useEffect, useState } from 'react';
import api from '../api/axios';
import type { DashboardData } from '../types';
import toast from 'react-hot-toast';

function StatCard({ label, value, color }: { label: string; value: number; color: string }) {
  return (
    <div className={`bg-white rounded-xl border border-gray-100 shadow-sm p-5`}>
      <p className="text-sm text-gray-500">{label}</p>
      <p className={`text-3xl font-bold mt-1 ${color}`}>{value}</p>
    </div>
  );
}

export default function DashboardPage() {
  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.get('/reports/dashboard')
      .then(r => setData(r.data))
      .catch(() => toast.error('Failed to load dashboard'))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <div className="p-6 text-gray-400">Loading dashboard…</div>;
  if (!data) return null;

  const maxDaily = Math.max(...data.ticketsLast30Days.map(d => d.count), 1);

  return (
    <div className="max-w-5xl mx-auto p-6 space-y-8">
      <h1 className="text-2xl font-bold text-gray-800">Admin Dashboard</h1>

      {/* Overview stats */}
      <div className="grid grid-cols-2 md:grid-cols-5 gap-4">
        <StatCard label="Total" value={data.totalTickets} color="text-gray-800" />
        <StatCard label="Open" value={data.openTickets} color="text-blue-600" />
        <StatCard label="In Progress" value={data.inProgressTickets} color="text-yellow-600" />
        <StatCard label="Resolved" value={data.resolvedTickets} color="text-green-600" />
        <StatCard label="Closed" value={data.closedTickets} color="text-gray-500" />
      </div>

      <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5">
        <p className="text-sm text-gray-500">Average Resolution Time</p>
        <p className="text-3xl font-bold text-purple-600 mt-1">{data.avgResolutionHours.toFixed(1)} hrs</p>
      </div>

      {/* Category + Priority breakdown */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5">
          <h2 className="font-semibold text-gray-700 mb-4">By Category</h2>
          <div className="space-y-3">
            {data.ticketsByCategory.map(item => (
              <div key={item.label}>
                <div className="flex justify-between text-sm mb-1">
                  <span className="text-gray-600">{item.label}</span>
                  <span className="font-medium text-gray-800">{item.count}</span>
                </div>
                <div className="h-2 bg-gray-100 rounded-full">
                  <div className="h-2 bg-blue-500 rounded-full"
                    style={{ width: `${(item.count / data.totalTickets) * 100}%` }} />
                </div>
              </div>
            ))}
          </div>
        </div>

        <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5">
          <h2 className="font-semibold text-gray-700 mb-4">By Priority</h2>
          <div className="space-y-3">
            {data.ticketsByPriority.map(item => {
              const color = item.label === 'High' ? 'bg-red-500' : item.label === 'Medium' ? 'bg-orange-400' : 'bg-gray-400';
              return (
                <div key={item.label}>
                  <div className="flex justify-between text-sm mb-1">
                    <span className="text-gray-600">{item.label}</span>
                    <span className="font-medium text-gray-800">{item.count}</span>
                  </div>
                  <div className="h-2 bg-gray-100 rounded-full">
                    <div className={`h-2 rounded-full ${color}`}
                      style={{ width: `${(item.count / data.totalTickets) * 100}%` }} />
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* Daily chart — simple bar chart */}
      <div className="bg-white rounded-xl border border-gray-100 shadow-sm p-5">
        <h2 className="font-semibold text-gray-700 mb-4">Tickets Last 30 Days</h2>
        <div className="flex items-end gap-0.5 h-24">
          {data.ticketsLast30Days.map(d => (
            <div key={d.date} className="flex-1 flex flex-col items-center justify-end group">
              <div className="relative">
                <div className="hidden group-hover:block absolute bottom-full mb-1 left-1/2 -translate-x-1/2 bg-gray-800 text-white text-xs rounded px-1.5 py-0.5 whitespace-nowrap">
                  {d.date}: {d.count}
                </div>
              </div>
              <div className="w-full bg-blue-400 rounded-sm"
                style={{ height: `${(d.count / maxDaily) * 80}px`, minHeight: d.count > 0 ? '2px' : '0' }} />
            </div>
          ))}
        </div>
        <div className="flex justify-between text-xs text-gray-400 mt-1">
          <span>{data.ticketsLast30Days[0]?.date}</span>
          <span>{data.ticketsLast30Days[data.ticketsLast30Days.length - 1]?.date}</span>
        </div>
      </div>

      {/* Agent performance table */}
      <div className="bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
        <div className="px-5 py-4 border-b border-gray-100">
          <h2 className="font-semibold text-gray-700">Agent Performance</h2>
        </div>
        {data.agentPerformance.length === 0 ? (
          <p className="p-5 text-sm text-gray-400">No agents yet.</p>
        ) : (
          <table className="w-full text-sm">
            <thead className="bg-gray-50 text-gray-500 uppercase text-xs">
              <tr>
                <th className="px-5 py-3 text-left">Agent</th>
                <th className="px-5 py-3 text-right">Assigned</th>
                <th className="px-5 py-3 text-right">Resolved</th>
                <th className="px-5 py-3 text-right">Avg Resolution</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {data.agentPerformance.map(a => (
                <tr key={a.agentName} className="hover:bg-gray-50">
                  <td className="px-5 py-3 font-medium text-gray-800">{a.agentName}</td>
                  <td className="px-5 py-3 text-right text-gray-600">{a.totalAssigned}</td>
                  <td className="px-5 py-3 text-right text-green-600 font-medium">{a.resolved}</td>
                  <td className="px-5 py-3 text-right text-gray-600">{a.avgResolutionHours} hrs</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
