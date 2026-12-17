import { useState, useEffect } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import * as signalR from '@microsoft/signalr';
import { useAuth } from '../context/AuthContext';
import type { Notification } from '../types';
import api from '../api/axios';
import toast from 'react-hot-toast';

export default function Navbar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [showNotifs, setShowNotifs] = useState(false);

  const unread = notifications.filter(n => !n.isRead).length;

  // Load notifications on mount
  useEffect(() => {
    if (!user) return;
    api.get('/notifications').then(r => setNotifications(r.data));
  }, [user]);

  // SignalR connection for real-time push
  useEffect(() => {
    if (!user) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5000/hubs/notifications', {
        accessTokenFactory: () => user.token,
      })
      .withAutomaticReconnect()
      .build();

    connection.on('ReceiveNotification', (notif: Notification) => {
      setNotifications(prev => [notif, ...prev]);
      toast(notif.title, { icon: '🔔' });
    });

    connection.start().catch(() => {/* ignore if API not running */});

    return () => { connection.stop(); };
  }, [user]);

  const markAllRead = async () => {
    await api.put('/notifications/read-all');
    setNotifications(prev => prev.map(n => ({ ...n, isRead: true })));
  };

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <nav className="bg-white border-b border-gray-200 px-6 py-3 flex items-center justify-between">
      <div className="flex items-center gap-6">
        <Link to="/tickets" className="text-lg font-bold text-blue-600">SmartDesk</Link>
        <Link to="/tickets" className="text-sm text-gray-600 hover:text-blue-600 transition">Tickets</Link>
        {user?.role === 'Admin' && (
          <Link to="/dashboard" className="text-sm text-gray-600 hover:text-blue-600 transition">Dashboard</Link>
        )}
      </div>

      <div className="flex items-center gap-4">
        {/* Notification bell */}
        <div className="relative">
          <button onClick={() => setShowNotifs(!showNotifs)}
            className="relative text-gray-500 hover:text-gray-700 p-1">
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2}
                d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6 6 0 00-4-5.659V4a2 2 0 10-4 0v1.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0a3 3 0 11-6 0h6z" />
            </svg>
            {unread > 0 && (
              <span className="absolute -top-1 -right-1 bg-red-500 text-white text-xs w-4 h-4 rounded-full flex items-center justify-center">
                {unread > 9 ? '9+' : unread}
              </span>
            )}
          </button>

          {showNotifs && (
            <div className="absolute right-0 mt-1 w-80 bg-white rounded-xl shadow-lg border border-gray-100 z-50 overflow-hidden">
              <div className="flex items-center justify-between px-4 py-2 border-b border-gray-100">
                <span className="font-medium text-sm text-gray-700">Notifications</span>
                {unread > 0 && (
                  <button onClick={markAllRead} className="text-xs text-blue-600 hover:underline">
                    Mark all read
                  </button>
                )}
              </div>
              <div className="max-h-72 overflow-y-auto divide-y divide-gray-50">
                {notifications.length === 0 ? (
                  <p className="p-4 text-sm text-gray-400 text-center">No notifications</p>
                ) : notifications.slice(0, 20).map(n => (
                  <div key={n.id} className={`px-4 py-3 ${!n.isRead ? 'bg-blue-50' : ''}`}>
                    <p className="text-sm font-medium text-gray-700">{n.title}</p>
                    <p className="text-xs text-gray-500 mt-0.5">{n.message}</p>
                    <p className="text-xs text-gray-400 mt-1">{new Date(n.createdAt).toLocaleString()}</p>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>

        <span className="text-sm text-gray-600 hidden sm:block">{user?.fullName}</span>
        <span className="text-xs bg-gray-100 text-gray-600 px-2 py-0.5 rounded-full">{user?.role}</span>
        <button onClick={handleLogout}
          className="text-sm text-gray-500 hover:text-red-500 transition">
          Sign out
        </button>
      </div>
    </nav>
  );
}
