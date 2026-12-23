import { useState } from 'react';
import toast from 'react-hot-toast';
import api from '../api/axios';

const emptyForm = { firstName: '', lastName: '', email: '', password: '' };

const fields = [
  { key: 'firstName', label: 'First name', type: 'text' },
  { key: 'lastName', label: 'Last name', type: 'text' },
  { key: 'email', label: 'Email', type: 'email' },
  { key: 'password', label: 'Password (min. 8)', type: 'password' },
] as const;

export default function AddAgentForm({ onCreated }: { onCreated: () => void }) {
  const [form, setForm] = useState(emptyForm);
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await api.post('/users/agents', form);
      toast.success('Agent created');
      setForm(emptyForm);
      onCreated();
    } catch (err: any) {
      toast.error(err.response?.data?.message ?? 'Failed to create agent');
    } finally {
      setSaving(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="bg-white rounded-2xl border border-gray-200 shadow-sm p-5">
      <h2 className="font-semibold text-gray-800 mb-4">Add Agent</h2>
      <div className="grid grid-cols-1 md:grid-cols-5 gap-3">
        {fields.map(f => (
          <input
            key={f.key}
            type={f.type}
            required
            minLength={f.key === 'password' ? 8 : undefined}
            autoComplete="off"
            aria-label={f.label}
            placeholder={f.label}
            value={form[f.key]}
            onChange={e => setForm({ ...form, [f.key]: e.target.value })}
            className="border border-gray-300 rounded-xl px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-purple-400"
          />
        ))}
        <button
          type="submit"
          disabled={saving}
          className="bg-purple-600 hover:bg-purple-700 text-white text-sm font-medium rounded-xl py-2 transition disabled:opacity-50"
        >
          {saving ? 'Creating…' : 'Create agent'}
        </button>
      </div>
    </form>
  );
}
