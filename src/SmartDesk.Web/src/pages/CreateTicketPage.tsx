import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../api/axios';
import toast from 'react-hot-toast';

export default function CreateTicketPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState({ title: '', description: '' });
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      const { data } = await api.post('/tickets', form);
      toast.success(`Ticket created! AI predicted: ${data.category} / ${data.priority}`);
      navigate(`/tickets/${data.id}`);
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to create ticket');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="max-w-2xl mx-auto p-6">
      <h1 className="text-2xl font-bold text-gray-800 mb-1">New Support Ticket</h1>
      <p className="text-sm text-gray-500 mb-6">
        Our AI will automatically detect the category and priority from your description.
      </p>

      <div className="bg-white rounded-2xl shadow-sm border border-gray-100 p-6">
        <form onSubmit={handleSubmit} className="space-y-5">
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">Title</label>
            <input required value={form.title}
              onChange={e => setForm({ ...form, title: e.target.value })}
              placeholder="Briefly describe your issue"
              className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">Description</label>
            <textarea required value={form.description}
              onChange={e => setForm({ ...form, description: e.target.value })}
              rows={6}
              placeholder="Describe the problem in detail — the AI reads this to predict category and priority…"
              className="w-full border border-gray-300 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 resize-none"
            />
          </div>

          <div className="flex items-center gap-3 p-3 bg-blue-50 rounded-lg">
            <span className="text-blue-500 text-lg">🤖</span>
            <p className="text-xs text-blue-700">
              Category and priority are predicted automatically by our ML model — no need to select them.
            </p>
          </div>

          <div className="flex gap-3 justify-end">
            <button type="button" onClick={() => navigate('/tickets')}
              className="px-4 py-2 text-sm text-gray-600 border border-gray-300 rounded-lg hover:bg-gray-50 transition">
              Cancel
            </button>
            <button type="submit" disabled={loading}
              className="px-4 py-2 text-sm font-medium bg-blue-600 hover:bg-blue-700 text-white rounded-lg transition disabled:opacity-50">
              {loading ? 'Submitting…' : 'Submit Ticket'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
