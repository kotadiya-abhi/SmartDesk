import axios from 'axios';
import toast from 'react-hot-toast';

const api = axios.create({
  baseURL: 'http://localhost:5089/api',
});

// Attach JWT to every request automatically
api.interceptors.request.use((config) => {
  const stored = sessionStorage.getItem('smartdesk_user');
  if (stored) {
    const user = JSON.parse(stored);
    config.headers.Authorization = `Bearer ${user.token}`;
  }
  return config;
});

// If token expired (401), show message then redirect to login
api.interceptors.response.use(
  (res) => res,
  (err) => {
    if (err.response?.status === 401) {
      sessionStorage.removeItem('smartdesk_user');
      toast.error('Your session has expired. Please log in again.', { duration: 3000 });
      setTimeout(() => { window.location.href = '/login'; }, 1500);
    }
    return Promise.reject(err);
  }
);

export default api;
