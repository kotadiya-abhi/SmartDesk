import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import api from '../api/axios';
import type { Ticket, PagedResult } from '../types';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

const statusConfig: Record<string, { label: string; dot: string; badge: string }> = {
  Open:       { label: 'Open',        dot: 'bg-blue-500',   badge: 'bg-blue-50 text-blue-700 ring-1 ring-blue-200' },
  InProgress: { label: 'In Progress', dot: 'bg-amber-500',  badge: 'bg-amber-50 text-amber-700 ring-1 ring-amber-200' },
  Resolved:   { label: 'Resolved',    dot: 'bg-emerald-500',badge: 'bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200' },
  Closed:     { label: 'Closed',      dot: 'bg-gray-400',   badge: 'bg-gray-100 text-gray-600 ring-1 ring-gray-200' },
};

const priorityConfig: Record<string, { badge: string; dot: string }> = {
  High:   { badge: 'bg-red-50 text-red-700 ring-1 ring-red-200',     dot: 'bg-red-500' },
  Medium: { badge: 'bg-orange-50 text-orange-700 ring-1 ring-orange-200', dot: 'bg-orange-400' },
  Low:    { badge: 'bg-gray-100 text-gray-600 ring-1 ring-gray-200', dot: 'bg-gray-400' },
};

const categoryIcons: Record<string, string> = {
  Bug: '🐛', Billing: '💳', Feature: '✨', Access: '🔑',
};

const STATUS_OPTIONS = [
  { value: 'Open', label: 'Open' },
  { value: 'InProgress', label: 'In Progress' },
  { value: 'Resolved', label: 'Resolved' },
  { value: 'Closed', label: 'Closed' },
];

export default function TicketsPage() {
  const { user } = useAuth();
  const [result, setResult] = useState<PagedResult<Ticket> | null>(null);
  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState('');
  const [unassignedOnly, setUnassignedOnly] = useState(false);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [updatingStatus, setUpdatingStatus] = useState<string | null>(null);

  const isAdmin = user?.role === 'Admin';
  const isAgent = user?.role === 'Agent';

  // Debounce search input by 400ms
  useEffect(() => {
    const t = setTimeout(() => { setDebouncedSearch(search); setPage(1); }, 400);
    return () => clearTimeout(t);
  }, [search]);

  const fetchTickets = () => {
    setLoading(true);
    const params: any = { page, pageSize: 10 };
    if (statusFilter) params.status = statusFilter;
    if (unassignedOnly) params.unassigned = true;
    if (debouncedSearch.trim()) params.search = debouncedSearch.trim();
    api.get('/tickets', { params })
      .then(r => setResult(r.data))
      .catch(() => toast.error('Failed to load tickets'))
      .finally(() => setLoading(false));
  };

  useEffect(() => { fetchTickets(); }, [page, statusFilter, unassignedOnly, debouncedSearch]);

  const handleQuickStatus = async (ticketId: string, newStatus: string) => {
    const statusMap: Record<string, number> = { Open: 0, InProgress: 1, Resolved: 2, Closed: 3 };
    setUpdatingStatus(ticketId);
    try {
      await api.put(`/tickets/${ticketId}/status`, { status: statusMap[newStatus] });
      setResult(prev => prev ? {
        ...prev,
        items: prev.items.map(t => t.id === ticketId ? { ...t, status: newStatus } : t)
      } : prev);
      toast.success('Status updated');
    } catch {
      toast.error('Failed to update status');
    } finally {
      setUpdatingStatus(null);
    }
  };

  const totalPages = result ? Math.ceil(result.totalCount / result.pageSize) : 1;

  const statuses = [
    { value: '', label: 'All Statuses' },
    { value: '0', label: 'Open' },
    { value: '1', label: 'In Progress' },
    { value: '2', label: 'Resolved' },
    { value: '3', label: 'Closed' },
  ];

  return (
    <div className="p-6 max-w-6xl mx-auto">
      {/* Header */}
      <div className="flex items-center justify-between mb-4 flex-wrap gap-3">
        <div>
          <div className="flex items-center gap-2 mb-0.5">
            <h1 className="text-xl font-bold text-gray-900">
              {isAdmin ? 'All Tickets' : isAgent ? 'My Queue' : 'My Tickets'}
            </h1>
            <span className={`text-xs font-semibold px-2 py-0.5 rounded-full ${
              isAdmin ? 'bg-purple-100 text-purple-700' :
              isAgent ? 'bg-blue-100 text-blue-700' :
              'bg-emerald-100 text-emerald-700'
            }`}>
              {isAdmin ? 'Admin' : isAgent ? 'Agent' : 'User'}
            </span>
          </div>
          <p className="text-sm text-gray-500">
            {isAdmin
              ? `${result?.totalCount ?? 0} ticket${result?.totalCount !== 1 ? 's' : ''} across all users`
              : isAgent
              ? `${result?.totalCount ?? 0} ticket${result?.totalCount !== 1 ? 's' : ''} — assigned to you & unassigned`
              : `${result?.totalCount ?? 0} ticket${result?.totalCount !== 1 ? 's' : ''} submitted by you`}
          </p>
        </div>
        <div className="flex items-center gap-3 flex-wrap">
          {/* Unassigned toggle — Admin only */}
          {isAdmin && (
            <button
              onClick={() => { setUnassignedOnly(v => !v); setPage(1); }}
              className={`flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-medium border transition-all ${
                unassignedOnly
                  ? 'bg-amber-50 text-amber-700 border-amber-300 shadow-sm'
                  : 'bg-white text-gray-500 border-gray-200 hover:border-amber-300 hover:text-amber-600'
              }`}
            >
              <span className={`w-1.5 h-1.5 rounded-full ${unassignedOnly ? 'bg-amber-500' : 'bg-gray-300'}`} />
              Unassigned only
            </button>
          )}

          {/* Status filter pills */}
          <div className="flex items-center gap-1 bg-white border border-gray-200 rounded-xl p-1 shadow-sm">
            {statuses.map(s => (
              <button
                key={s.value}
                onClick={() => { setStatusFilter(s.value); setPage(1); }}
                className={`px-3 py-1.5 rounded-lg text-xs font-medium transition-all ${
                  statusFilter === s.value
                    ? 'bg-indigo-600 text-white shadow-sm'
                    : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
                }`}
              >
                {s.label}
              </button>
            ))}
          </div>

          {user?.role === 'User' && (
            <Link
              to="/tickets/new"
              className="flex items-center gap-1.5 bg-indigo-600 hover:bg-indigo-700 text-white text-sm font-medium px-4 py-2 rounded-xl transition-all shadow-sm"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M12 4v16m8-8H4" />
              </svg>
              New Ticket
            </Link>
          )}
        </div>
      </div>

      {/* Search bar */}
      <div className="relative mb-4">
        <svg className="absolute left-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400 pointer-events-none" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
          <path strokeLinecap="round" strokeLinejoin="round" d="M21 21l-4.35-4.35M17 11A6 6 0 1 1 5 11a6 6 0 0 1 12 0z" />
        </svg>
        <input
          type="text"
          value={search}
          onChange={e => setSearch(e.target.value)}
          placeholder="Search tickets by title or description…"
          className="w-full pl-10 pr-4 py-2.5 text-sm border border-gray-200 rounded-xl bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:border-transparent transition placeholder-gray-400 shadow-sm"
        />
        {search && (
          <button
            onClick={() => setSearch('')}
            className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        )}
      </div>

      {/* Table */}
      {loading ? (
        <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-16 text-center">
          <div className="inline-flex items-center gap-2 text-gray-400">
            <svg className="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
              <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
              <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
            </svg>
            Loading tickets…
          </div>
        </div>
      ) : result?.items.length === 0 ? (
        <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-16 text-center">
          <div className="text-4xl mb-3">{unassignedOnly ? '✅' : '📭'}</div>
          <p className="text-gray-500 font-medium">{unassignedOnly ? 'No unassigned tickets' : 'No tickets found'}</p>
          <p className="text-gray-400 text-sm mt-1">
            {unassignedOnly
              ? 'All tickets have been assigned to agents'
              : statusFilter ? 'Try a different status filter' : user?.role === 'User' ? 'Create your first support ticket' : 'No tickets yet'}
          </p>
        </div>
      ) : (
        <div className="bg-white rounded-2xl border border-gray-200 shadow-sm overflow-hidden">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-gray-100 bg-gray-50/80">
                <th className="px-5 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Title</th>
                <th className="px-4 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Category</th>
                <th className="px-4 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Priority</th>
                <th className="px-4 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Status</th>
                <th className="px-4 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Assigned To</th>
                <th className="px-4 py-3.5 text-left text-xs font-semibold text-gray-500 uppercase tracking-wider">Created</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {result?.items.map(ticket => {
                const sc = statusConfig[ticket.status];
                const pc = priorityConfig[ticket.priority];
                return (
                  <tr key={ticket.id} className="hover:bg-indigo-50/30 transition-colors group">
                    <td className="px-5 py-4">
                      <Link to={`/tickets/${ticket.id}`}
                        className="font-medium text-gray-800 hover:text-indigo-600 transition-colors group-hover:text-indigo-600 line-clamp-1">
                        {ticket.title}
                      </Link>
                    </td>
                    <td className="px-4 py-4">
                      <span className="flex items-center gap-1.5 text-gray-600 text-sm">
                        <span>{categoryIcons[ticket.category] ?? '📋'}</span>
                        {ticket.category}
                      </span>
                    </td>
                    <td className="px-4 py-4">
                      {pc ? (
                        <span className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-medium ${pc.badge}`}>
                          <span className={`w-1.5 h-1.5 rounded-full ${pc.dot}`} />
                          {ticket.priority}
                        </span>
                      ) : <span className="text-gray-400">—</span>}
                    </td>
                    <td className="px-4 py-4">
                      {/* Agents get a quick-update dropdown; others see a badge */}
                      {isAgent ? (
                        <select
                          value={ticket.status}
                          disabled={updatingStatus === ticket.id}
                          onChange={e => handleQuickStatus(ticket.id, e.target.value)}
                          onClick={e => e.stopPropagation()}
                          className={`text-xs font-medium rounded-lg border px-2 py-1 focus:outline-none focus:ring-2 focus:ring-indigo-400 transition cursor-pointer ${sc?.badge ?? 'bg-gray-50 text-gray-600'}`}
                        >
                          {STATUS_OPTIONS.map(o => (
                            <option key={o.value} value={o.value}>{o.label}</option>
                          ))}
                        </select>
                      ) : sc ? (
                        <span className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-medium ${sc.badge}`}>
                          <span className={`w-1.5 h-1.5 rounded-full ${sc.dot}`} />
                          {sc.label}
                        </span>
                      ) : <span className="text-gray-400">—</span>}
                    </td>
                    <td className="px-4 py-4">
                      {ticket.assignedTo ? (
                        <div className="flex items-center gap-2">
                          <div className="w-6 h-6 bg-indigo-100 text-indigo-700 rounded-full flex items-center justify-center text-xs font-bold flex-shrink-0">
                            {ticket.assignedTo.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2)}
                          </div>
                          <span className="text-gray-600 text-sm truncate max-w-24">{ticket.assignedTo}</span>
                        </div>
                      ) : (
                        <span className="inline-flex items-center gap-1 text-amber-600 text-xs font-medium bg-amber-50 px-2 py-1 rounded-full ring-1 ring-amber-200">
                          <span className="w-1.5 h-1.5 rounded-full bg-amber-400" />
                          Unassigned
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-4 text-gray-400 text-sm whitespace-nowrap">
                      {new Date(ticket.createdAt).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-between mt-5">
          <p className="text-sm text-gray-500">
            Page {page} of {totalPages}
          </p>
          <div className="flex items-center gap-2">
            <button
              disabled={page === 1}
              onClick={() => setPage(p => p - 1)}
              className="flex items-center gap-1 px-3 py-1.5 text-sm border border-gray-200 rounded-lg text-gray-600 hover:bg-gray-50 disabled:opacity-40 disabled:cursor-not-allowed transition-all"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M15 19l-7-7 7-7" />
              </svg>
              Prev
            </button>
            <button
              disabled={page === totalPages}
              onClick={() => setPage(p => p + 1)}
              className="flex items-center gap-1 px-3 py-1.5 text-sm border border-gray-200 rounded-lg text-gray-600 hover:bg-gray-50 disabled:opacity-40 disabled:cursor-not-allowed transition-all"
            >
              Next
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 5l7 7-7 7" />
              </svg>
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
