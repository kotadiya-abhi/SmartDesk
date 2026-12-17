import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import api from '../api/axios';
import type { Ticket } from '../types';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

interface Agent { id: string; fullName: string; }

const statusOptions = ['Open', 'InProgress', 'Resolved', 'Closed'];

const statusColor: Record<string, string> = {
  Open: 'bg-blue-100 text-blue-700',
  InProgress: 'bg-yellow-100 text-yellow-700',
  Resolved: 'bg-green-100 text-green-700',
  Closed: 'bg-gray-100 text-gray-600',
};

export default function TicketDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();
  const [ticket, setTicket] = useState<Ticket | null>(null);
  const [comment, setComment] = useState('');
  const [isInternal, setIsInternal] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [newStatus, setNewStatus] = useState('');
  const [agents, setAgents] = useState<Agent[]>([]);
  const [selectedAgent, setSelectedAgent] = useState('');

  const load = () =>
    api.get(`/tickets/${id}`).then(r => {
      setTicket(r.data);
      setNewStatus(r.data.status);
    });

  useEffect(() => { load(); }, [id]);

  // Load agents list for admin assign dropdown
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
      toast.success('Comment added');
      load();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to add comment');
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
    const statusMap: Record<string, number> = { Open: 0, InProgress: 1, Resolved: 2, Closed: 3 };
    try {
      await api.put(`/tickets/${id}/status`, { status: statusMap[newStatus] });
      toast.success('Status updated');
      load();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to update status');
    }
  };

  if (!ticket) return <div className="p-6 text-gray-400">Loading…</div>;

  return (
    <div className="max-w-3xl mx-auto p-6">
      <button onClick={() => navigate('/tickets')} className="text-sm text-gray-500 hover:text-blue-600 mb-4">
        ← Back to tickets
      </button>

      {/* Ticket header */}
      <div className="bg-white rounded-2xl shadow-sm border border-gray-100 p-6 mb-5">
        <div className="flex items-start justify-between gap-4">
          <h1 className="text-xl font-bold text-gray-800">{ticket.title}</h1>
          <span className={`px-2 py-1 rounded-full text-xs font-medium whitespace-nowrap ${statusColor[ticket.status] ?? ''}`}>
            {ticket.status}
          </span>
        </div>
        <p className="text-gray-600 mt-3 text-sm leading-relaxed">{ticket.description}</p>
        <div className="mt-4 grid grid-cols-2 gap-3 text-xs text-gray-500">
          <span><b>Category:</b> {ticket.category}</span>
          <span><b>Priority:</b> {ticket.priority}</span>
          <span><b>Created by:</b> {ticket.createdBy}</span>
          <span><b>Assigned to:</b> {ticket.assignedTo ?? 'Unassigned'}</span>
          <span><b>Created:</b> {new Date(ticket.createdAt).toLocaleString()}</span>
          {ticket.resolvedAt && <span><b>Resolved:</b> {new Date(ticket.resolvedAt).toLocaleString()}</span>}
        </div>

        {/* Status update — agents and admins */}
        {(user?.role === 'Agent' || user?.role === 'Admin') && (
          <div className="mt-5 flex items-center gap-3 pt-4 border-t border-gray-100">
            <select value={newStatus} onChange={e => setNewStatus(e.target.value)}
              className="border border-gray-300 rounded-lg px-3 py-1.5 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500">
              {statusOptions.map(s => <option key={s} value={s}>{s}</option>)}
            </select>
            <button onClick={updateStatus}
              className="bg-green-600 hover:bg-green-700 text-white text-sm px-4 py-1.5 rounded-lg transition">
              Update Status
            </button>
          </div>
        )}

        {/* Assign to agent — admin only */}
        {user?.role === 'Admin' && (
          <div className="mt-3 flex items-center gap-3 pt-3 border-t border-gray-100">
            <span className="text-sm text-gray-500 whitespace-nowrap">Assign to:</span>
            <select value={selectedAgent} onChange={e => setSelectedAgent(e.target.value)}
              className="flex-1 border border-gray-300 rounded-lg px-3 py-1.5 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500">
              <option value="">— Select Agent —</option>
              {agents.map(a => (
                <option key={a.id} value={a.id}>{a.fullName}</option>
              ))}
            </select>
            <button onClick={assignAgent} disabled={!selectedAgent}
              className="bg-blue-600 hover:bg-blue-700 text-white text-sm px-4 py-1.5 rounded-lg transition disabled:opacity-40">
              Assign
            </button>
          </div>
        )}
      </div>

      {/* Comments */}
      <div className="bg-white rounded-2xl shadow-sm border border-gray-100 p-6">
        <h2 className="font-semibold text-gray-700 mb-4">
          Comments ({ticket.comments.length})
        </h2>

        <div className="space-y-3 mb-5">
          {ticket.comments.length === 0 && (
            <p className="text-sm text-gray-400">No comments yet.</p>
          )}
          {ticket.comments.map(c => (
            <div key={c.id}
              className={`p-3 rounded-lg text-sm ${c.isInternal ? 'bg-yellow-50 border border-yellow-200' : 'bg-gray-50'}`}>
              <div className="flex items-center justify-between mb-1">
                <span className="font-medium text-gray-700">{c.writtenBy}</span>
                <div className="flex items-center gap-2">
                  {c.isInternal && (
                    <span className="text-xs bg-yellow-200 text-yellow-800 px-1.5 py-0.5 rounded">Internal</span>
                  )}
                  <span className="text-xs text-gray-400">{new Date(c.createdAt).toLocaleString()}</span>
                </div>
              </div>
              <p className="text-gray-600">{c.message}</p>
            </div>
          ))}
        </div>

        {/* Add comment form */}
        <form onSubmit={submitComment} className="space-y-3">
          <textarea value={comment} onChange={e => setComment(e.target.value)}
            rows={3} placeholder="Write a comment…"
            className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 resize-none"
          />
          <div className="flex items-center justify-between">
            {(user?.role === 'Agent' || user?.role === 'Admin') && (
              <label className="flex items-center gap-2 text-sm text-gray-600 cursor-pointer">
                <input type="checkbox" checked={isInternal}
                  onChange={e => setIsInternal(e.target.checked)}
                  className="rounded" />
                Internal note (hidden from user)
              </label>
            )}
            <button type="submit" disabled={submitting || !comment.trim()}
              className="ml-auto bg-blue-600 hover:bg-blue-700 text-white text-sm px-4 py-2 rounded-lg transition disabled:opacity-50">
              {submitting ? 'Posting…' : 'Post Comment'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
