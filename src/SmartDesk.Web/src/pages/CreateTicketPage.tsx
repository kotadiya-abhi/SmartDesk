import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../api/axios';
import toast from 'react-hot-toast';

const TITLE_MIN = 10;
const TITLE_MAX = 100;
const DESC_MIN = 20;
const DESC_MAX = 1000;

function charCountClass(len: number, min: number, max: number) {
  if (len === 0) return 'text-gray-400';
  if (len < min) return 'text-amber-500';
  if (len > max) return 'text-red-500';
  return 'text-emerald-600';
}

export default function CreateTicketPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState({ title: '', description: '' });
  const [loading, setLoading] = useState(false);
  const [touched, setTouched] = useState({ title: false, description: false });

  const titleLen = form.title.trim().length;
  const descLen = form.description.trim().length;

  const titleError = touched.title && titleLen < TITLE_MIN
    ? `Title must be at least ${TITLE_MIN} characters`
    : touched.title && titleLen > TITLE_MAX
    ? `Title must be under ${TITLE_MAX} characters`
    : null;

  const descError = touched.description && descLen < DESC_MIN
    ? `Description must be at least ${DESC_MIN} characters`
    : touched.description && descLen > DESC_MAX
    ? `Description must be under ${DESC_MAX} characters`
    : null;

  const isValid = titleLen >= TITLE_MIN && titleLen <= TITLE_MAX &&
                  descLen >= DESC_MIN  && descLen <= DESC_MAX;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setTouched({ title: true, description: true });
    if (!isValid) return;
    setLoading(true);
    try {
      const { data } = await api.post('/tickets', form);
      toast.success(`Ticket created! AI detected: ${data.category} · ${data.priority} priority`);
      navigate(`/tickets/${data.id}`);
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to create ticket');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="p-6 max-w-2xl mx-auto">
      {/* Back */}
      <button
        onClick={() => navigate('/tickets')}
        className="flex items-center gap-1.5 text-sm text-gray-500 hover:text-indigo-600 transition-colors mb-5 group"
      >
        <svg className="w-4 h-4 group-hover:-translate-x-0.5 transition-transform" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
          <path strokeLinecap="round" strokeLinejoin="round" d="M15 19l-7-7 7-7" />
        </svg>
        Back to tickets
      </button>

      <div className="mb-6">
        <h1 className="text-xl font-bold text-gray-900">New Support Ticket</h1>
        <p className="text-sm text-gray-500 mt-1">
          Describe your issue and our AI will automatically categorize and prioritize it.
        </p>
      </div>

      <div className="bg-white rounded-2xl border border-gray-200 shadow-sm p-6">
        {/* AI badge */}
        <div className="flex items-center gap-3 p-3.5 bg-indigo-50 border border-indigo-100 rounded-xl mb-6">
          <div className="w-8 h-8 bg-indigo-600 rounded-lg flex items-center justify-center flex-shrink-0">
            <svg className="w-4 h-4 text-white" fill="currentColor" viewBox="0 0 20 20">
              <path fillRule="evenodd" d="M11.3 1.046A1 1 0 0112 2v5h4a1 1 0 01.82 1.573l-7 10A1 1 0 018 18v-5H4a1 1 0 01-.82-1.573l7-10a1 1 0 011.12-.38z" clipRule="evenodd" />
            </svg>
          </div>
          <div>
            <p className="text-sm font-semibold text-indigo-900">AI-Powered Categorization</p>
            <p className="text-xs text-indigo-600 mt-0.5">
              Our ML model reads your title and description to automatically set the category and priority — no need to select them.
            </p>
          </div>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          {/* Title */}
          <div>
            <div className="flex items-center justify-between mb-1.5">
              <label className="text-sm font-semibold text-gray-700">
                Issue Title <span className="text-red-500">*</span>
              </label>
              <span className={`text-xs font-mono ${charCountClass(titleLen, TITLE_MIN, TITLE_MAX)}`}>
                {titleLen}/{TITLE_MAX}
              </span>
            </div>
            <input
              value={form.title}
              onChange={e => setForm({ ...form, title: e.target.value })}
              onBlur={() => setTouched(t => ({ ...t, title: true }))}
              placeholder="e.g. App crashes when clicking submit button"
              maxLength={TITLE_MAX + 50}
              className={`w-full border rounded-xl px-4 py-2.5 text-sm bg-white focus:outline-none focus:ring-2 focus:border-transparent transition placeholder-gray-400 ${
                titleError ? 'border-red-300 focus:ring-red-400' : 'border-gray-200 focus:ring-indigo-500'
              }`}
            />
            {titleError ? (
              <p className="text-xs text-red-500 mt-1">{titleError}</p>
            ) : (
              <p className="text-xs text-gray-400 mt-1">
                {titleLen < TITLE_MIN && titleLen > 0
                  ? `${TITLE_MIN - titleLen} more characters needed`
                  : 'Be concise — a good title helps the AI predict correctly.'}
              </p>
            )}
          </div>

          {/* Description */}
          <div>
            <div className="flex items-center justify-between mb-1.5">
              <label className="text-sm font-semibold text-gray-700">
                Description <span className="text-red-500">*</span>
              </label>
              <span className={`text-xs font-mono ${charCountClass(descLen, DESC_MIN, DESC_MAX)}`}>
                {descLen}/{DESC_MAX}
              </span>
            </div>
            <textarea
              value={form.description}
              onChange={e => setForm({ ...form, description: e.target.value })}
              onBlur={() => setTouched(t => ({ ...t, description: true }))}
              rows={6}
              maxLength={DESC_MAX + 100}
              placeholder="Describe the issue in detail. Include what you were doing, what happened, and any error messages you saw…"
              className={`w-full border rounded-xl px-4 py-3 text-sm bg-white focus:outline-none focus:ring-2 focus:border-transparent transition resize-none placeholder-gray-400 ${
                descError ? 'border-red-300 focus:ring-red-400' : 'border-gray-200 focus:ring-indigo-500'
              }`}
            />
            {descError ? (
              <p className="text-xs text-red-500 mt-1">{descError}</p>
            ) : (
              <p className="text-xs text-gray-400 mt-1">
                {descLen < DESC_MIN && descLen > 0
                  ? `${DESC_MIN - descLen} more characters needed`
                  : 'The more detail you provide, the better the AI can prioritize your ticket.'}
              </p>
            )}
          </div>

          <div className="flex items-center gap-3 pt-2">
            <button
              type="button"
              onClick={() => navigate('/tickets')}
              className="flex-1 sm:flex-none px-5 py-2.5 text-sm font-medium text-gray-600 border border-gray-200 rounded-xl hover:bg-gray-50 transition-all"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={loading}
              className="flex-1 sm:flex-none flex items-center justify-center gap-2 px-6 py-2.5 text-sm font-semibold bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl transition-all shadow-sm disabled:opacity-50 disabled:cursor-not-allowed"
            >
              {loading ? (
                <>
                  <svg className="animate-spin w-4 h-4" fill="none" viewBox="0 0 24 24">
                    <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                    <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
                  </svg>
                  Submitting…
                </>
              ) : (
                <>
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
                  </svg>
                  Submit Ticket
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
