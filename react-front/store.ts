
import { create } from 'zustand';
import { User, TodoList, AuthResponse, Todo } from './types';

interface AppState {
  user: User | null;
  token: string | null;
  lists: TodoList[];
  isLoading: boolean;
  setAuth: (auth: AuthResponse | null) => void;
  upsertList: (list: TodoList) => void;
  setLists: (lists: TodoList[]) => void;
  addList: (list: TodoList) => void;
  addTodo: (listId: number, todo: Todo) => void;
  toggleTodo: (listId: number, todoId: number) => void;
  deleteTodo: (listId: number, todoId: number) => void;
  setLoading: (loading: boolean) => void;
  logout: () => void;
}

const storedToken = localStorage.getItem('taskflow_token');
const storedEmail = localStorage.getItem('taskflow_email');
const storedFullName = localStorage.getItem('taskflow_full_name');

export const useStore = create<AppState>((set) => ({
  user: storedToken && storedEmail ? { id: storedEmail, email: storedEmail, fullName: storedFullName || undefined } : null,
  token: storedToken,
  lists: [],
  isLoading: false,
  setAuth: (auth) => {
    if (auth) {
      localStorage.setItem('taskflow_token', auth.token);
      localStorage.setItem('taskflow_email', auth.user.email);
      if (auth.user.fullName) {
        localStorage.setItem('taskflow_full_name', auth.user.fullName);
      } else {
        localStorage.removeItem('taskflow_full_name');
      }
      set({ user: auth.user, token: auth.token });
    } else {
      localStorage.removeItem('taskflow_token');
      localStorage.removeItem('taskflow_email');
      localStorage.removeItem('taskflow_full_name');
      set({ user: null, token: null });
    }
  },
  upsertList: (list) => set((state) => {
    const existingIndex = state.lists.findIndex((l) => l.id === list.id);
    if (existingIndex === -1) {
      return { lists: [list, ...state.lists] };
    }
    const updated = [...state.lists];
    updated[existingIndex] = list;
    return { lists: updated };
  }),
  setLists: (lists) => set({ lists }),
  addList: (newList) => set((state) => ({ lists: [newList, ...state.lists] })),
  addTodo: (listId, todo) => set((state) => ({
    lists: state.lists.map(l => l.id === listId ? { ...l, todos: [...(l.todos || []), todo] } : l)
  })),
  toggleTodo: (listId, todoId) => set((state) => ({
    lists: state.lists.map(l => l.id === listId ? {
      ...l,
      todos: l.todos?.map(t => t.id === todoId ? { ...t, isCompleted: !t.isCompleted } : t)
    } : l)
  })),
  deleteTodo: (listId, todoId) => set((state) => ({
    lists: state.lists.map(l => l.id === listId ? {
      ...l,
      todos: l.todos?.filter(t => t.id !== todoId)
    } : l)
  })),
  setLoading: (isLoading) => set({ isLoading }),
  logout: () => {
    localStorage.removeItem('taskflow_token');
    localStorage.removeItem('taskflow_email');
    localStorage.removeItem('taskflow_full_name');
    set({ user: null, token: null, lists: [] });
  },
}));
