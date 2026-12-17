export interface User {
  userId: string;
  fullName: string;
  email: string;
  role: 'User' | 'Agent' | 'Admin';
  token: string;
  expiresAt: string;
}

export interface Ticket {
  id: string;
  title: string;
  description: string;
  status: string;
  category: string;
  priority: string;
  createdBy: string;
  assignedTo: string | null;
  createdAt: string;
  resolvedAt: string | null;
  comments: Comment[];
}

export interface Comment {
  id: string;
  message: string;
  writtenBy: string;
  isInternal: boolean;
  createdAt: string;
}

export interface Attachment {
  id: string;
  fileName: string;
  contentType: string;
  fileSize: number;
  uploadedBy: string;
  createdAt: string;
}

export interface Notification {
  id: string;
  title: string;
  message: string;
  isRead: boolean;
  type: number;
  createdAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface DashboardData {
  totalTickets: number;
  openTickets: number;
  inProgressTickets: number;
  resolvedTickets: number;
  closedTickets: number;
  avgResolutionHours: number;
  ticketsByCategory: { label: string; count: number }[];
  ticketsByPriority: { label: string; count: number }[];
  ticketsLast30Days: { date: string; count: number }[];
  agentPerformance: {
    agentName: string;
    totalAssigned: number;
    resolved: number;
    avgResolutionHours: number;
  }[];
}
