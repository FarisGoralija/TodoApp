
import React, { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { useParams, Link, Navigate, useNavigate } from 'react-router-dom';
import { 
  ArrowLeft, 
  Share2, 
  MoreVertical, 
  Plus, 
  CheckCircle, 
  Circle, 
  Trash2, 
  Flag,
  Calendar as CalendarIcon,
  Search,
  X,
  Mail,
  ShieldCheck,
  ShieldAlert
} from 'lucide-react';
import Button from '../components/Button';
import Input from '../components/Input';
import { Todo, Priority, AccessLevel } from '../types';
import { useStore } from '../store';
import toast from 'react-hot-toast';
import { listApi, todoApi } from '../api';

const ListDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const listId = Number(id);
  const { lists, upsertList, setLists } = useStore();
  
  const currentList = lists.find(l => l.id === listId);
  const [isLoadingList, setIsLoadingList] = useState(true);
  const [isListMissing, setIsListMissing] = useState(false);
  const [activeFilter, setActiveFilter] = useState<'all' | 'active' | 'completed'>('all');
  const [searchTerm, setSearchTerm] = useState('');
  
  // Modals state
  const [isTaskModalOpen, setIsTaskModalOpen] = useState(false);
  const [isShareModalOpen, setIsShareModalOpen] = useState(false);
  const [isListActionsOpen, setIsListActionsOpen] = useState(false);

  // New Task Form State
  const [newTask, setNewTask] = useState({
    title: '',
    description: '',
    priority: 'Medium' as Priority,
    dueDate: new Date().toISOString().split('T')[0]
  });

  // Share Form State
  const [shareForm, setShareForm] = useState({
    email: '',
    accessLevel: 'Read' as AccessLevel
  });

  useEffect(() => {
    if (!Number.isFinite(listId) || listId <= 0) {
      setIsListMissing(true);
      setIsLoadingList(false);
      return;
    }

    const loadList = async () => {
      setIsLoadingList(true);
      setIsListMissing(false);
      try {
        const list = await listApi.getListById(listId);
        upsertList(list);
      } catch (err: any) {
        if (err.response?.status === 404) {
          setIsListMissing(true);
        } else {
          toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to load list');
        }
      } finally {
        setIsLoadingList(false);
      }
    };

    loadList();
  }, [listId, upsertList]);

  if (isLoadingList) {
    return (
      <div className="py-16 text-center text-slate-500 font-medium">Loading list...</div>
    );
  }

  if (isListMissing || !currentList) return <Navigate to="/dashboard" replace />;

  const handleAddTask = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newTask.title.trim()) return toast.error('Task title is required');

    try {
      const created = await todoApi.createTodo(listId, {
        title: newTask.title,
        description: newTask.description,
        dueDate: new Date(newTask.dueDate).toISOString(),
        priority: newTask.priority,
      });
      upsertList({ ...currentList, todos: [...(currentList.todos || []), created] });
      setNewTask({ title: '', description: '', priority: 'Medium', dueDate: new Date().toISOString().split('T')[0] });
      setIsTaskModalOpen(false);
      toast.success('Task added!');
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to add task');
    }
  };

  const handleDeleteList = async () => {
    const confirmed = window.confirm('Delete this list? This will remove all tasks in it.');
    if (!confirmed) return;

    try {
      await listApi.deleteList(listId);
      setLists(lists.filter((list) => list.id !== listId));
      toast.success('List deleted successfully');
      navigate('/dashboard');
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to delete list');
    }
  };

  const handleShare = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!shareForm.email.trim()) return toast.error('Email is required');

    try {
      await listApi.shareList(listId, shareForm.email, shareForm.accessLevel);
      toast.success(`Shared with ${shareForm.email} as ${shareForm.accessLevel}`);
      setShareForm({ email: '', accessLevel: 'Read' });
      setIsShareModalOpen(false);
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to share list');
    }
  };

  const filteredTodos = (currentList.todos || [])
    .filter(t => {
      if (activeFilter === 'active') return !t.isCompleted;
      if (activeFilter === 'completed') return t.isCompleted;
      return true;
    })
    .filter(t => 
      t.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
      t.description.toLowerCase().includes(searchTerm.toLowerCase())
    )
    .sort((a, b) => {
      const priorityRank: Record<Priority, number> = { High: 0, Medium: 1, Low: 2 };
      const priorityDiff = priorityRank[a.priority] - priorityRank[b.priority];
      if (priorityDiff !== 0) return priorityDiff;

      const getDueTime = (dueDate?: string) => {
        if (!dueDate) return Number.POSITIVE_INFINITY;
        const date = new Date(dueDate);
        return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
      };

      const dueDiff = getDueTime(a.dueDate) - getDueTime(b.dueDate);
      if (dueDiff !== 0) return dueDiff;

      return a.title.localeCompare(b.title, undefined, { sensitivity: 'base' });
    });

  const priorityColors = {
    High: 'text-red-600 bg-red-50',
    Medium: 'text-amber-600 bg-amber-50',
    Low: 'text-green-600 bg-green-50'
  };

  const isOverdue = (dueDate?: string) => {
    if (!dueDate) return false;
    const d = new Date(dueDate);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return d < today;
  };

  const getOverdueDays = (dueDate?: string) => {
    if (!dueDate) return 0;
    const d = new Date(dueDate);
    const dueStart = new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
    const now = new Date();
    const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime();
    return Math.max(0, Math.floor((todayStart - dueStart) / (1000 * 60 * 60 * 24)));
  };

  const getDaysUntilDue = (dueDate?: string) => {
    if (!dueDate) return 0;
    const d = new Date(dueDate);
    const dueStart = new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
    const now = new Date();
    const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime();
    return Math.max(0, Math.floor((dueStart - todayStart) / (1000 * 60 * 60 * 24)));
  };

  const handleToggleTodo = async (todo: Todo) => {
    try {
      const updated = await todoApi.updateTodoCompletion(listId, todo.id, !todo.isCompleted);
      upsertList({
        ...currentList,
        todos: (currentList.todos || []).map((t) => (t.id === todo.id ? updated : t)),
      });
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to update task');
    }
  };

  const handleDeleteTodo = async (todoId: number) => {
    try {
      await todoApi.deleteTodo(listId, todoId);
      upsertList({
        ...currentList,
        todos: (currentList.todos || []).filter((t) => t.id !== todoId),
      });
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to delete task');
    }
  };

  return (
    <div className="space-y-6 animate-fade-in pb-20 relative">
      <div className="flex flex-col gap-6">
        <div className="flex items-center justify-between">
          <Link to="/dashboard" className="inline-flex items-center gap-2 text-slate-500 hover:text-blue-600 transition-colors">
            <ArrowLeft className="w-5 h-5" />
            <span className="font-medium">Back to Lists</span>
          </Link>
          <div className="relative flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => setIsShareModalOpen(true)}>
              <Share2 className="w-4 h-4 mr-2" />
              Share
            </Button>
            <Button
              variant="ghost"
              size="sm"
              className="w-9 h-9 p-0"
              onClick={() => setIsListActionsOpen((prev) => !prev)}
            >
              <MoreVertical className="w-5 h-5" />
            </Button>
            {isListActionsOpen && (
              <div className="absolute right-0 top-11 z-10 min-w-[140px] rounded-xl border border-slate-200 bg-white shadow-lg p-1">
                <button
                  type="button"
                  onClick={handleDeleteList}
                  className="w-full rounded-lg px-3 py-2 text-left text-sm font-medium text-red-600 hover:bg-red-50"
                >
                  Delete list
                </button>
              </div>
            )}
          </div>
        </div>

        <div>
          <h1 className="text-3xl font-extrabold text-slate-900">{currentList.title}</h1>
          <p className="text-slate-500 mt-2 max-w-2xl">{currentList.description}</p>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-4 py-4 border-y border-slate-100">
          <div className="flex items-center gap-1 p-1 bg-slate-100 rounded-lg">
            {(['all', 'active', 'completed'] as const).map((filter) => (
              <button
                key={filter}
                onClick={() => setActiveFilter(filter)}
                className={`px-4 py-1.5 text-xs font-bold rounded-md capitalize transition-all ${
                  activeFilter === filter ? 'bg-white text-blue-600 shadow-sm' : 'text-slate-500 hover:text-slate-700'
                }`}
              >
                {filter}
              </button>
            ))}
          </div>
          <div className="flex items-center gap-3">
            <div className="relative w-48 hidden sm:block">
              {/* Fix: Remove incorrect 'size' prop which expects a number but received a string 'sm' */}
              <Input 
                placeholder="Search tasks..." 
                className="h-9"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                icon={<Search className="w-3.5 h-3.5" />}
              />
            </div>
            <Button size="sm" onClick={() => setIsTaskModalOpen(true)}>
              <Plus className="w-4 h-4 mr-2" />
              Add Task
            </Button>
          </div>
        </div>
      </div>

      <div className="space-y-3">
        {filteredTodos.map((todo) => (
          <div 
            key={todo.id} 
            className={`group bg-white p-4 rounded-xl border transition-all duration-200 flex items-start gap-4 ${
              todo.isCompleted ? 'border-slate-100 bg-slate-50/50' : 'border-slate-200 shadow-sm hover:shadow-md'
            }`}
          >
            <button 
              onClick={() => handleToggleTodo(todo)}
              className={`mt-1 flex-shrink-0 transition-colors ${todo.isCompleted ? 'text-green-500' : 'text-slate-300 hover:text-blue-500'}`}
            >
              {todo.isCompleted ? <CheckCircle className="w-6 h-6" /> : <Circle className="w-6 h-6" />}
            </button>
            
            <div className="flex-grow min-w-0">
              <div className="flex items-start justify-between gap-4">
                <h3 className={`font-semibold text-sm sm:text-base transition-all ${todo.isCompleted ? 'text-slate-400 line-through' : 'text-slate-900'}`}>
                  {todo.title}
                </h3>
                <div className="flex items-center gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                  <button onClick={() => handleDeleteTodo(todo.id)} className="p-1.5 text-slate-400 hover:text-red-500 rounded-lg hover:bg-red-50"><Trash2 className="w-4 h-4" /></button>
                </div>
              </div>
              
              <p className={`text-sm mt-1 mb-4 ${todo.isCompleted ? 'text-slate-400' : 'text-slate-500'}`}>
                {todo.description}
              </p>

              <div className="flex flex-wrap items-center gap-4">
                <span className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-bold ${priorityColors[todo.priority]}`}>
                  <Flag className="w-3 h-3" />
                  {todo.priority}
                </span>
                <div
                  className={`flex items-center gap-1.5 text-xs font-medium ${
                    isOverdue(todo.dueDate) && !todo.isCompleted
                      ? 'text-red-600'
                      : todo.dueDate && !todo.isCompleted
                      ? 'text-green-600'
                      : 'text-slate-400'
                  }`}
                  title={todo.dueDate ? `Due on ${new Date(todo.dueDate).toLocaleDateString()}` : undefined}
                >
                  <CalendarIcon className="w-3.5 h-3.5" />
                  {isOverdue(todo.dueDate) && !todo.isCompleted
                    ? `Overdue by ${getOverdueDays(todo.dueDate)} day${getOverdueDays(todo.dueDate) === 1 ? '' : 's'}`
                    : todo.dueDate && !todo.isCompleted
                    ? getDaysUntilDue(todo.dueDate) === 0
                      ? 'Due today'
                      : `Due in ${getDaysUntilDue(todo.dueDate)} day${getDaysUntilDue(todo.dueDate) === 1 ? '' : 's'}`
                    : `Due: ${todo.dueDate ? new Date(todo.dueDate).toLocaleDateString() : 'N/A'}`}
                </div>
              </div>
            </div>
          </div>
        ))}

        {filteredTodos.length === 0 && (
          <div className="text-center py-16 bg-white rounded-2xl border border-slate-100">
            <p className="text-slate-400 font-medium">No tasks found match the criteria.</p>
          </div>
        )}
      </div>

      {/* Add Task Modal */}
      {isTaskModalOpen && createPortal(
        <div className="fixed inset-0 z-[100] flex items-center justify-center p-4 backdrop-blur-sm bg-white/5 animate-fade-in">
          <div className="bg-white w-full max-w-md rounded-2xl shadow-2xl overflow-hidden border border-slate-200">
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-100">
              <h2 className="text-lg font-bold text-slate-900">Add New Task</h2>
              <button onClick={() => setIsTaskModalOpen(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleAddTask} className="p-6 space-y-4">
              <Input
                label="Task Title"
                placeholder="What needs to be done?"
                value={newTask.title}
                onChange={(e) => setNewTask(prev => ({ ...prev, title: e.target.value }))}
                autoFocus
              />
              <div className="space-y-1.5">
                <label className="text-sm font-medium text-slate-700">Notes (Optional)</label>
                <textarea
                  className="w-full rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm transition-all focus:outline-none focus:ring-2 focus:border-blue-500 focus:ring-blue-100 min-h-[80px]"
                  placeholder="Additional details..."
                  value={newTask.description}
                  onChange={(e) => setNewTask(prev => ({ ...prev, description: e.target.value }))}
                />
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-1.5">
                  <label className="text-sm font-medium text-slate-700">Priority</label>
                  <select
                    className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:border-blue-500 focus:ring-blue-100"
                    value={newTask.priority}
                    onChange={(e) => setNewTask(prev => ({ ...prev, priority: e.target.value as Priority }))}
                  >
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                  </select>
                </div>
                <div className="space-y-1.5">
                  <label className="text-sm font-medium text-slate-700">Due Date</label>
                  <input
                    type="date"
                    className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:border-blue-500 focus:ring-blue-100"
                    value={newTask.dueDate}
                    onChange={(e) => setNewTask(prev => ({ ...prev, dueDate: e.target.value }))}
                  />
                </div>
              </div>
              <div className="flex gap-3 pt-2">
                <Button type="button" variant="outline" className="flex-1" onClick={() => setIsTaskModalOpen(false)}>Cancel</Button>
                <Button type="submit" className="flex-1">Add Task</Button>
              </div>
            </form>
          </div>
        </div>,
        document.body
      )}

      {/* Share Modal */}
      {isShareModalOpen && createPortal(
        <div className="fixed inset-0 z-[100] flex items-center justify-center p-4 backdrop-blur-sm bg-white/5 animate-fade-in">
          <div className="bg-white w-full max-w-md rounded-2xl shadow-2xl overflow-hidden border border-slate-200">
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-100">
              <div className="flex items-center gap-2">
                <Share2 className="w-5 h-5 text-blue-600" />
                <h2 className="text-lg font-bold text-slate-900">Share List</h2>
              </div>
              <button onClick={() => setIsShareModalOpen(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleShare} className="p-6 space-y-6">
              <Input
                label="User Email"
                placeholder="colleague@example.com"
                icon={<Mail className="w-4 h-4" />}
                value={shareForm.email}
                onChange={(e) => setShareForm(prev => ({ ...prev, email: e.target.value }))}
              />
              <div className="space-y-3">
                <label className="text-sm font-medium text-slate-700">Access Level</label>
                <div className="grid grid-cols-2 gap-4">
                  <button
                    type="button"
                    onClick={() => setShareForm(prev => ({ ...prev, accessLevel: 'Read' }))}
                    className={`flex items-center gap-3 p-4 rounded-xl border-2 transition-all ${
                      shareForm.accessLevel === 'Read' 
                        ? 'border-blue-600 bg-blue-50 text-blue-600' 
                        : 'border-slate-100 bg-slate-50 text-slate-500 hover:border-slate-200'
                    }`}
                  >
                    <ShieldCheck className="w-6 h-6" />
                    <div className="text-left">
                      <p className="font-bold text-sm">Read Only</p>
                      <p className="text-[10px] opacity-80">Can view & track</p>
                    </div>
                  </button>
                  <button
                    type="button"
                    onClick={() => setShareForm(prev => ({ ...prev, accessLevel: 'Write' }))}
                    className={`flex items-center gap-3 p-4 rounded-xl border-2 transition-all ${
                      shareForm.accessLevel === 'Write' 
                        ? 'border-blue-600 bg-blue-50 text-blue-600' 
                        : 'border-slate-100 bg-slate-50 text-slate-500 hover:border-slate-200'
                    }`}
                  >
                    <ShieldAlert className="w-6 h-6" />
                    <div className="text-left">
                      <p className="font-bold text-sm">Full Access</p>
                      <p className="text-[10px] opacity-80">Can edit & delete</p>
                    </div>
                  </button>
                </div>
              </div>
              <div className="flex gap-3 pt-2">
                <Button type="button" variant="outline" className="flex-1" onClick={() => setIsShareModalOpen(false)}>Cancel</Button>
                <Button type="submit" className="flex-1">Send Invite</Button>
              </div>
            </form>
          </div>
        </div>,
        document.body
      )}
    </div>
  );
};

export default ListDetailPage;
