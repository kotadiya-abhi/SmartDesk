import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import api from '../api/axios';
import type { Ticket } from '../types';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

interface Agent { id: string; fullName: string; }

const statusOptions = ['Open', 'InProgress', 'Resolved', 'Closed'];
const statusMap: Record<string, number> = { Open: 0, InProgress: 1, Resolved: 2, Closed: 3 };

const statusConfig: Record<string, { label: string; badge: string }> = {
  Open:       { label: 'Open',        badge: 'bg-blue-50 text-blue-700 ring-1 ring-blue-200' },
  InProgress: { label: 'In Progress', badge: 'bg-amber-50 text-amber-700 ring-1 ring-amber-200' },
  Resolved:   { label: 'Resolved',    badge: 'bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200' },
  Closed:     { label: 'Closed',      badge: 'bg-gray-100 text-gray-600 ring-1 ring-gray-200' },
};

const priorityConfig: Record<string, { badge: string }> = {
  High:   { badge: 'bg-red-50 text-red-700 ring-1 ring-red-200' },
  Medium: { badge: 'bg-orange-50 text-orange-700 ring-1 ring-orange-200' },
  Low:    { badge: 'bg-gray-100 text-gray-600 ring-1 ring-gray-200' },
};

const categoryIcons: Record<string, string> = {
  Bug: '🐛', Billing: '💳', Feature: '✨', Access: '🔑',
};

function getInitials(name: string) {
  return name.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2);
}

function avatarColor(name: string) {
  const colors = [
    'bg-indigo-500', 'bg-purple-500', 'bg-pink-500', 'bg-rose-500',
    'bg-orange-500', 'bg-teal-500', 'bg-cyan-500', 'bg-green-500',
  ];
  const idx = name.charCodeAt(0) % colors.length;
  return colors[idx];
}

function TicketDetailSkeleton() {
  return (
    <div className="p-6 max-w-4xl mx-auto animate-pulse">
      <div className="h-4 w-24 bg-gray-200 rounded mb-6" />
      <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-6 mb-5">
        <div className="h-6 w-2/3 bg-gray-200 rounded mb-3" />
        <div className="flex gap-2 mb-5">
          <div className="h-5 w-16 bg-gray-200 rounded-full" />
          <div className="h-5 w-16 bg-gray-200 rounded-full" />
          <div className="h-5 w-16 bg-gray-200 rounded-full" />
        </div>
        <div className="space-y-2">
          <div className="h-3 bg-gray-200 rounded w-full" />
          <div className="h-3 bg-gray-200 rounded w-5/6" />
          <div className="h-3 bg-gray-200 rounded w-4/6" />
        </div>
      </div>
      <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-6">
        <div className="h-4 w-32 bg-gray-200 rounded mb-4" />
        {[1, 2].map(i => (
          <div key={i} className="flex gap-3 mb-5">
            <div className="w-8 h-8 bg-gray-200 rounded-full flex-shrink-0" />
            <div className="flex-1 space-y-2">
              <div className="h-3 w-24 bg-gray-200 rounded" />
              <div className="h-3 w-full bg-gray-200 rounded" />
              <div className="h-3 w-3/4 bg-gray-200 rounded" />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

export default function TicketDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();
  const [ticket, setTicket] = useState<Ticket | null>(null);
  const [loadingTicket, setLoadingTicket] = useState(true);
  const [notFound, setNotFound] = useState(false);
  const [comment, setComment] = useState('');
  const [isInternal, setIsInternal] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [newStatus, setNewStatus] = useState('');
  const [agents, setAgents] = useState<Agent[]>([]);
  const [selectedAgent, setSelectedAgent] = useState('');

  const load = (showSkeleton = false) => {
    if (showSkeleton) setLoadingTicket(true);
    return api.get(`/tickets/${id}`)
      .then(r => { setTicket(r.data); setNewStatus(r.data.status); })
      .catch(err => {
        if (err.response?.status === 404 || err.response?.status === 403) setNotFound(true);
      })
      .finally(() => setLoadingTicket(false));
  };

  useEffect(() => { load(true); }, [id]);

  useEffect(() => {
    if (user?.role === 'Admin') {
      api.get('/users/agents').then(r => setAgents(r.data));
    }
  }, [user]);

  const submitComment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!comment.trim()) return;
    setSubmitting(true);
    try {
      await api.post(`/tickets/${id}/comments`, { message: comment, isInternal });
      setComment('');
      toast.success('Comment posted');
      load();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to post comment');
    } finally {
      setSubmitting(false);
    }
  };

  const assignAgent = async () => {
    if (!selectedAgent) return;
    try {
      await api.put(`/tickets/${id}/assign`, { agentId: selectedAgent });
      toast.success('Ticket assigned!');
      load();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to assign ticket');
    }
  };

  const updateStatus = async () => {
    try {
      await api.put(`/tickets/${id}/status`, { status: statusMap[newStatus] });
      toast.success('Status updated');
      load();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to update status');
    }
  };

  if (loadingTicket) return <TicketDetailSkeleton />;

  if (notFound || !ticket) return (
    <div className="p-6 flex flex-col items-center justify-center min-h-96 text-center">
      <div className="text-5xl mb-4">🔍</div>
      <h2 className="text-lg font-bold text-gray-800 mb-1">Ticket not found</h2>
      <p className="text-sm text-gray-500 mb-5">This ticket doesn't exist or you don't have permission to view it.</p>
      <button
        onClick={() => navigate('/tickets')}
        className="px-4 py-2 bg-indigo-600 text-white text-sm font-medium rounded-xl hover:bg-indigo-700 transition"
      >
        Back to tickets
      </button>
    </div>
  );

  const sc = statusConfig[ticket.status];
  const pc = priorityConfig[ticket.priority];

  return (
    <div className="p-6 max-w-4xl mx-auto">
      {/* Back button */}
      <button
        onClick={() => navigate('/tickets')}
        className="flex items-center gap-1.5 text-sm text-gray-500 hover:text-indigo-600 transition-colors mb-5 group"
      >
        <svg className="w-4 h-4 group-hover:-translate-x-0.5 transition-transform" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
          <path strokeLinecap="round" strokeLinejoin="round" d="M15 19l-7-7 7-7" />
        </svg>
        Back to tickets
      </button>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-5">
        {/* Left: ticket body + comments */}
        <div className="lg:col-span-2 space-y-5">

          {/* Ticket card */}
          <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-6">
            <div className="flex items-start justify-between gap-4 mb-4">
              <h1 className="text-lg font-bold text-gray-900 leading-snug">{ticket.title}</h1>
              {sc && (
                <span className={`flex-shrink-0 px-3 py-1 rounded-full text-xs font-medium ${sc.badge}`}>
                  {sc.label}
                </span>
              )}
            </div>
            <p className="text-gray-600 text-sm leading-relaxed whitespace-pre-wrap">{ticket.description}</p>
          </div>

          {/* Comments */}
          <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-6">
            <h2 className="font-semibold text-gray-800 mb-5 flex items-center gap-2">
              <svg className="w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
              </svg>
              Conversation
              <span className="text-xs font-normal text-gray-400 bg-gray-100 px-2 py-0.5 rounded-full">
                {ticket.comments.length}
              </span>
            </h2>

            {ticket.comments.length === 0 ? (
              <div className="text-center py-8">
                <div className="text-3xl mb-2">💬</div>
                <p className="text-gray-400 text-sm">No comments yet. Be the first to reply.</p>
              </div>
            ) : (
              <div className="space-y-4 mb-6">
                {ticket.comments.map(c => (
                  <div key={c.id} className={`flex gap-3 ${c.isInternal ? 'opacity-90' : ''}`}>
                    {/* Avatar */}
                    <div className={`w-8 h-8 rounded-full flex items-center justify-center text-white text-xs font-bold flex-shrink-0 ${avatarColor(c.writtenBy)}`}>
                      {getInitials(c.writtenBy)}
                    </div>
                    {/* Bubble */}
                    <div className="flex-1 min-w-0">
                      <div className={`rounded-2xl rounded-tl-sm px-4 py-3 ${
                        c.isInternal
                          ? 'bg-amber-50 border border-amber-200'
                          : 'bg-gray-50 border border-gray-100'
                      }`}>
                        <div className="flex items-center justify-between gap-2 mb-1.5">
                          <span className="text-sm font-semibold text-gray-800">{c.writtenBy}</span>
                          <div className="flex items-center gap-2 flex-shrink-0">
                            {c.isInternal ? (
                              <span className="inline-flex items-center gap-1 text-xs bg-amber-100 text-amber-700 px-2 py-0.5 rounded-full font-medium">
                                <svg className="w-3 h-3" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                                  <path strokeLinecap="round" strokeLinejoin="round" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
                                </svg>
                                Internal note
                              </span>
                            ) : (
                              <span className="inline-flex items-center gap-1 text-xs bg-green-50 text-green-600 px-2 py-0.5 rounded-full font-medium">
                                <svg className="w-3 h-3" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                                  <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                                  <path strokeLinecap="round" strokeLinejoin="round" d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
                                </svg>
                                Visible to all
                              </span>
                            )}
                            <span className="text-xs text-gray-400">
                              {new Date(c.createdAt).toLocaleString('en-US', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' })}
                            </span>
                          </div>
                        </div>
                        <p className="text-sm text-gray-700 leading-relaxed">{c.message}</p>
                      </div>
                      {c.isInternal && (
                        <p className="text-xs text-amber-600 mt-1 ml-1">
                          🔒 This note is hidden from the customer — only agents and admins can see it.
                        </p>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            )}

            {/* Add comment form */}
            <form onSubmit={submitComment} className="border-t border-gray-100 pt-5">
              {/* Internal / Public toggle for agents & admins */}
              {(user?.role === 'Agent' || user?.role === 'Admin') && (
                <div className="flex gap-2 mb-3">
                  <button
                    type="button"
                    onClick={() => setIsInternal(false)}
                    className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-medium transition-all ${
                      !isInternal
                        ? 'bg-green-100 text-green-700 ring-1 ring-green-300'
                        : 'bg-gray-100 text-gray-500 hover:bg-gray-200'
                    }`}
                  >
                    <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                      <path strokeLinecap="round" strokeLinejoin="round" d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
                    </svg>
                    Public Reply
                  </button>
                  <button
                    type="button"
                    onClick={() => setIsInternal(true)}
                    className={`flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-medium transition-all ${
                      isInternal
                        ? 'bg-amber-100 text-amber-700 ring-1 ring-amber-300'
                        : 'bg-gray-100 text-gray-500 hover:bg-gray-200'
                    }`}
                  >
                    <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                      <path strokeLinecap="round" strokeLinejoin="round" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
                    </svg>
                    Internal Note
                  </button>
                </div>
              )}

              {/* Hint about visibility */}
              {(user?.role === 'Agent' || user?.role === 'Admin') && (
                <p className={`text-xs mb-2 px-1 ${isInternal ? 'text-amber-600' : 'text-green-600'}`}>
                  {isInternal
                    ? '🔒 Internal note — only agents & admins can see this. The customer will NOT see it.'
                    : '👁️ Public reply — the customer, agents, and admins can all see this.'}
                </p>
              )}

              <textarea
                value={comment}
                onChange={e => setComment(e.target.value)}
                rows={3}
                placeholder={isInternal ? 'Add an internal note for the team…' : 'Write your reply…'}
                className={`w-full border rounded-xl px-4 py-3 text-sm focus:outline-none focus:ring-2 resize-none transition ${
                  isInternal
                    ? 'border-amber-200 bg-amber-50/50 focus:ring-amber-400 placeholder-amber-300'
                    : 'border-gray-200 bg-white focus:ring-indigo-400 placeholder-gray-400'
                }`}
              />
              <div className="flex justify-end mt-2">
                <button
                  type="submit"
                  disabled={submitting || !comment.trim()}
                  className={`flex items-center gap-2 text-sm font-medium px-5 py-2 rounded-xl transition-all shadow-sm disabled:opacity-50 disabled:cursor-not-allowed ${
                    isInternal
                      ? 'bg-amber-500 hover:bg-amber-600 text-white'
                      : 'bg-indigo-600 hover:bg-indigo-700 text-white'
                  }`}
                >
                  {submitting ? (
                    <>
                      <svg className="animate-spin w-4 h-4" fill="none" viewBox="0 0 24 24">
                        <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                        <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
                      </svg>
                      Posting…
                    </>
                  ) : (
                    <>
                      <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                        <path strokeLinecap="round" strokeLinejoin="round" d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
                      </svg>
                      {isInternal ? 'Save Note' : 'Send Reply'}
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>

        {/* Right: ticket metadata + actions */}
        <div className="space-y-4">
          {/* Ticket details */}
          <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
            <h3 className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-4">Ticket Details</h3>
            <div className="space-y-3">
              <div className="flex items-center justify-between">
                <span className="text-xs text-gray-500">Status</span>
                {sc && <span className={`px-2.5 py-1 rounded-full text-xs font-medium ${sc.badge}`}>{sc.label}</span>}
              </div>
              <div className="flex items-center justify-between">
                <span className="text-xs text-gray-500">Priority</span>
                {pc && <span className={`px-2.5 py-1 rounded-full text-xs font-medium ${pc.badge}`}>{ticket.priority}</span>}
              </div>
              <div className="flex items-center justify-between">
                <span className="text-xs text-gray-500">Category</span>
                <span className="text-xs font-medium text-gray-700">
                  {categoryIcons[ticket.category] ?? '📋'} {ticket.category}
                </span>
              </div>
              <div className="border-t border-gray-100 pt-3">
                <span className="text-xs text-gray-500 block mb-1">Created by</span>
                <div className="flex items-center gap-2">
                  <div className={`w-6 h-6 rounded-full flex items-center justify-center text-white text-xs font-bold ${avatarColor(ticket.createdBy)}`}>
                    {getInitials(ticket.createdBy)}
                  </div>
                  <span className="text-sm text-gray-700 font-medium">{ticket.createdBy}</span>
                </div>
              </div>
              <div>
                <span className="text-xs text-gray-500 block mb-1">Assigned to</span>
                {ticket.assignedTo ? (
                  <div className="flex items-center gap-2">
                    <div className={`w-6 h-6 rounded-full flex items-center justify-center text-white text-xs font-bold ${avatarColor(ticket.assignedTo)}`}>
                      {getInitials(ticket.assignedTo)}
                    </div>
                    <span className="text-sm text-gray-700 font-medium">{ticket.assignedTo}</span>
                  </div>
                ) : (
                  <span className="text-sm text-gray-400 italic">Unassigned</span>
                )}
              </div>
              <div>
                <span className="text-xs text-gray-500">Opened</span>
                <p className="text-sm text-gray-700 mt-0.5">
                  {new Date(ticket.createdAt).toLocaleDateString('en-US', { month: 'long', day: 'numeric', year: 'numeric' })}
                </p>
              </div>
              {ticket.resolvedAt && (
                <div>
                  <span className="text-xs text-gray-500">Resolved</span>
                  <p className="text-sm text-emerald-600 font-medium mt-0.5">
                    {new Date(ticket.resolvedAt).toLocaleDateString('en-US', { month: 'long', day: 'numeric', year: 'numeric' })}
                  </p>
                </div>
              )}
            </div>
          </div>

          {/* Agent/Admin actions */}
          {(user?.role === 'Agent' || user?.role === 'Admin') && (
            <div className={`bg-white rounded-2xl border shadow-sm p-5 ${
              user?.role === 'Admin' ? 'border-purple-100' : 'border-blue-100'
            }`}>
              <h3 className={`text-xs font-semibold uppercase tracking-wider mb-4 ${
                user?.role === 'Admin' ? 'text-purple-500' : 'text-blue-500'
              }`}>Update Status</h3>
              <select
                value={newStatus}
                onChange={e => setNewStatus(e.target.value)}
                className="w-full border border-gray-200 rounded-xl px-3 py-2 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-400 mb-3"
              >
                {statusOptions.map(s => (
                  <option key={s} value={s}>
                    {s === 'InProgress' ? 'In Progress' : s}
                  </option>
                ))}
              </select>
              <button
                onClick={updateStatus}
                className={`w-full text-white text-sm font-medium py-2 rounded-xl transition-all shadow-sm ${
                  user?.role === 'Admin'
                    ? 'bg-purple-600 hover:bg-purple-700'
                    : 'bg-blue-600 hover:bg-blue-700'
                }`}
              >
                Save Status
              </button>
            </div>
          )}

          {/* Admin: assign agent */}
          {user?.role === 'Admin' && (
            <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
              <h3 className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-4">Assign Agent</h3>
              <select
                value={selectedAgent}
                onChange={e => setSelectedAgent(e.target.value)}
                className="w-full border border-gray-200 rounded-xl px-3 py-2 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-400 mb-3"
              >
                <option value="">— Select an agent —</option>
                {agents.map(a => (
                  <option key={a.id} value={a.id}>{a.fullName}</option>
                ))}
              </select>
              <button
                onClick={assignAgent}
                disabled={!selectedAgent}
                className="w-full bg-gray-800 hover:bg-gray-900 disabled:opacity-40 text-white text-sm font-medium py-2 rounded-xl transition-all shadow-sm disabled:cursor-not-allowed"
              >
                Assign
              </button>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
