
export type Priority = 'Low' | 'Medium' | 'High';
export type AccessLevel = 'Read' | 'Write';

export interface User {
  id: string;
  email: string;
  fullName?: string;
}

export interface Todo {
  id: number;
  title: string;
  description: string;
  isCompleted: boolean;
  completedAt?: string;
  createdAt?: string;
  dueDate?: string;
  priority: Priority;
  todoListId: number;
  isDeleted?: boolean;
}

export interface TodoList {
  id: number;
  title: string;
  description: string;
  createdAt?: string;
  ownerEmail?: string;
  isFavorite?: boolean;
  isDeleted?: boolean;
  deletedAt?: string;
  deletedBy?: string;
  todos?: Todo[];
  ownerId?: string;
  permission?: AccessLevel;
}

export interface AuthResponse {
  token: string;
  user: User;
}

export interface ListStats {
  total: number;
  completed: number;
  pending: number;
}
