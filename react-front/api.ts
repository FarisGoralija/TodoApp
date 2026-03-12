
import axios from 'axios';
import { AccessLevel, Priority, Todo, TodoList } from './types';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000';

const priorityToApiMap: Record<Priority, number> = {
  Low: 1,
  Medium: 2,
  High: 3,
};

const priorityFromApiMap: Record<number, Priority> = {
  1: 'Low',
  2: 'Medium',
  3: 'High',
};

const accessLevelToApiMap: Record<AccessLevel, number> = {
  Read: 1,
  Write: 2,
};

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor for injecting JWT
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('taskflow_token');
  if (token && config.headers) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Response interceptor for handling auth errors
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('taskflow_token');
      localStorage.removeItem('taskflow_email');
      localStorage.removeItem('taskflow_full_name');
      window.location.hash = '#/login';
    }
    return Promise.reject(error);
  }
);

interface IdentityLoginResponse {
  accessToken?: string;
  token?: string;
}

interface ApiTodo {
  id: number;
  title: string;
  description: string;
  isCompleted: boolean;
  completedAt?: string;
  createdAt: string;
  dueDate: string;
  priority: number;
  todoListId: number;
}

interface ApiTodoList {
  id: number;
  title: string;
  description?: string | null;
  createdAt?: string;
  ownerEmail?: string;
  isFavorite?: boolean;
}

interface ApiTodoListWithTodos extends ApiTodoList {
  todos: ApiTodo[];
}

const readApiField = <T>(obj: unknown, camelCaseName: string, pascalCaseName: string): T | undefined => {
  const source = obj as Record<string, unknown>;
  return (source?.[camelCaseName] as T | undefined) ?? (source?.[pascalCaseName] as T | undefined);
};

export const mapTodoFromApi = (todo: ApiTodo): Todo => ({
  id: readApiField<number>(todo, 'id', 'Id') ?? 0,
  title: readApiField<string>(todo, 'title', 'Title') ?? '',
  description: readApiField<string>(todo, 'description', 'Description') ?? '',
  isCompleted: readApiField<boolean>(todo, 'isCompleted', 'IsCompleted') ?? false,
  completedAt: readApiField<string>(todo, 'completedAt', 'CompletedAt'),
  createdAt: readApiField<string>(todo, 'createdAt', 'CreatedAt'),
  dueDate: readApiField<string>(todo, 'dueDate', 'DueDate'),
  priority: priorityFromApiMap[readApiField<number>(todo, 'priority', 'Priority') ?? 2] || 'Medium',
  todoListId: readApiField<number>(todo, 'todoListId', 'TodoListId') ?? 0,
  isDeleted: false,
});

export const mapTodoListFromApi = (list: ApiTodoList): TodoList => ({
  id: readApiField<number>(list, 'id', 'Id') ?? 0,
  title: readApiField<string>(list, 'title', 'Title') ?? '',
  description: readApiField<string | null>(list, 'description', 'Description') || '',
  createdAt: readApiField<string>(list, 'createdAt', 'CreatedAt'),
  ownerEmail: readApiField<string>(list, 'ownerEmail', 'OwnerEmail'),
  isFavorite: readApiField<boolean>(list, 'isFavorite', 'IsFavorite') ?? false,
  todos: [],
});

export const mapTodoListWithTodosFromApi = (list: ApiTodoListWithTodos): TodoList => ({
  id: readApiField<number>(list, 'id', 'Id') ?? 0,
  title: readApiField<string>(list, 'title', 'Title') ?? '',
  description: readApiField<string | null>(list, 'description', 'Description') || '',
  createdAt: readApiField<string>(list, 'createdAt', 'CreatedAt'),
  ownerEmail: readApiField<string>(list, 'ownerEmail', 'OwnerEmail'),
  isFavorite: readApiField<boolean>(list, 'isFavorite', 'IsFavorite') ?? false,
  todos: ((readApiField<ApiTodo[]>(list, 'todos', 'Todos') || [])).map(mapTodoFromApi),
});

export const authApi = {
  async register(email: string, password: string) {
    await api.post('/register', { email, password });
  },

  async login(email: string, password: string): Promise<string> {
    const response = await api.post<IdentityLoginResponse>('/login?useCookies=false', { email, password });
    const token = response.data?.accessToken || response.data?.token;
    if (!token) {
      throw new Error('Login succeeded but no token was returned by backend.');
    }
    return token;
  },
};

export const listApi = {
  async getLists(): Promise<TodoList[]> {
    const response = await api.get<ApiTodoList[]>('/api/lists');
    return response.data.map(mapTodoListFromApi);
  },

  async getListById(id: number): Promise<TodoList> {
    const response = await api.get<ApiTodoListWithTodos>(`/api/lists/${id}`);
    return mapTodoListWithTodosFromApi(response.data);
  },

  async createList(title: string, description: string): Promise<TodoList> {
    const response = await api.post<ApiTodoList>('/api/lists', { title, description });
    return mapTodoListFromApi(response.data);
  },

  async deleteList(id: number): Promise<void> {
    await api.delete(`/api/lists/${id}`);
  },

  async setFavorite(id: number, isFavorite: boolean): Promise<TodoList> {
    const response = await api.patch<ApiTodoList>(`/api/lists/${id}/favorite`, isFavorite);
    return mapTodoListFromApi(response.data);
  },

  async shareList(listId: number, email: string, accessLevel: AccessLevel): Promise<void> {
    await api.post(`/api/lists/${listId}/permissions`, {
      email,
      accessLevel: accessLevelToApiMap[accessLevel],
    });
  },
};

export const todoApi = {
  async createTodo(listId: number, todo: Pick<Todo, 'title' | 'description' | 'dueDate' | 'priority'>): Promise<Todo> {
    const response = await api.post<ApiTodo>(`/api/lists/${listId}/todos`, {
      title: todo.title,
      description: todo.description,
      dueDate: todo.dueDate,
      priority: priorityToApiMap[todo.priority],
    });
    return mapTodoFromApi(response.data);
  },

  async updateTodoCompletion(listId: number, todoId: number, isCompleted: boolean): Promise<Todo> {
    const response = await api.patch<ApiTodo>(`/api/lists/${listId}/todos/${todoId}/complete`, isCompleted);
    return mapTodoFromApi(response.data);
  },

  async deleteTodo(listId: number, todoId: number): Promise<void> {
    await api.delete(`/api/lists/${listId}/todos/${todoId}`);
  },
};

export default api;
