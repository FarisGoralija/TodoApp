
import React, { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { Plus, Search, Filter, MoreVertical, Calendar, CheckSquare, Clock, ListTodo, Star, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useStore } from '../store';
import Button from '../components/Button';
import Input from '../components/Input';
import toast from 'react-hot-toast';
import { listApi } from '../api';

const DashboardPage: React.FC = () => {
  const { user, lists, addList, setLists, setLoading } = useStore();
  const [searchTerm, setSearchTerm] = useState('');
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [activeMenuListId, setActiveMenuListId] = useState<number | null>(null);
  
  // New List Form State
  const [newList, setNewList] = useState({ title: '', description: '' });

  useEffect(() => {
    const loadLists = async () => {
      setLoading(true);
      try {
        const baseLists = await listApi.getLists();
        if (baseLists.length === 0) {
          setLists([]);
          return;
        }
        const detailedLists = await Promise.all(
          baseLists.map(async (list) => {
            const detailed = await listApi.getListById(list.id);
            return {
              ...detailed,
              createdAt: detailed.createdAt || list.createdAt,
              ownerEmail: detailed.ownerEmail || list.ownerEmail,
              isFavorite: detailed.isFavorite ?? list.isFavorite ?? false,
            };
          })
        );
        setLists(detailedLists);
      } catch (err: any) {
        toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to load lists');
      } finally {
        setLoading(false);
      }
    };

    loadLists();
  }, [setLists, setLoading]);

  const handleCreateList = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newList.title.trim()) return toast.error('Title is required');

    try {
      const list = await listApi.createList(newList.title, newList.description);
      addList({ ...list, todos: [] });
      setNewList({ title: '', description: '' });
      setIsModalOpen(false);
      toast.success('List created successfully!');
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to create list');
    }
  };

  const handleDeleteList = async (listId: number) => {
    const confirmed = window.confirm('Delete this list? This will remove all tasks in it.');
    if (!confirmed) return;

    try {
      await listApi.deleteList(listId);
      setLists(lists.filter((list) => list.id !== listId));
      setActiveMenuListId(null);
      toast.success('List deleted successfully');
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to delete list');
    }
  };

  const handleToggleFavorite = async (listId: number, isFavorite: boolean) => {
    try {
      const updated = await listApi.setFavorite(listId, !isFavorite);
      setLists(
        lists.map((list) =>
          list.id === listId
            ? {
                ...list,
                isFavorite: updated.isFavorite,
              }
            : list
        )
      );
    } catch (err: any) {
      toast.error(err.response?.data?.title || err.response?.data?.error || 'Failed to update favorite');
    }
  };

  const filteredLists = lists
    .filter(l => 
      l.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
      l.description.toLowerCase().includes(searchTerm.toLowerCase())
    )
    .sort((a, b) => {
      const favoriteDiff = (b.isFavorite ? 1 : 0) - (a.isFavorite ? 1 : 0);
      if (favoriteDiff !== 0) return favoriteDiff;
      return a.title.localeCompare(b.title, undefined, { sensitivity: 'base' });
    });

  const stats = {
    total: lists.reduce((acc, l) => acc + (l.todos?.length || 0), 0),
    completed: lists.reduce((acc, l) => acc + (l.todos?.filter(t => t.isCompleted).length || 0), 0),
  };

  return (
    <div className="space-y-8 animate-fade-in relative">
      <header className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Dashboard</h1>
          <p className="text-slate-500">Welcome back, {user?.fullName?.split(' ')[0] || 'User'}</p>
        </div>
        <div className="flex items-center gap-3">
          <div className="relative w-full md:w-64">
            <Input 
              placeholder="Search lists..." 
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              icon={<Search className="w-4 h-4" />}
            />
          </div>
          <Button onClick={() => setIsModalOpen(true)}>
            <Plus className="w-4 h-4 mr-2" />
            New List
          </Button>
        </div>
      </header>

      {/* Stats Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-6">
        <div className="bg-white p-6 rounded-2xl border border-slate-100 shadow-sm">
          <div className="flex items-center gap-4">
            <div className="p-3 rounded-xl bg-blue-50 text-blue-600">
              <CheckSquare className="w-6 h-6" />
            </div>
            <div>
              <p className="text-sm font-medium text-slate-500 uppercase tracking-wider">Total Tasks</p>
              <p className="text-2xl font-bold text-slate-900">{stats.total}</p>
            </div>
          </div>
        </div>
        <div className="bg-white p-6 rounded-2xl border border-slate-100 shadow-sm">
          <div className="flex items-center gap-4">
            <div className="p-3 rounded-xl bg-green-50 text-green-600">
              <Clock className="w-6 h-6" />
            </div>
            <div>
              <p className="text-sm font-medium text-slate-500 uppercase tracking-wider">Completed</p>
              <p className="text-2xl font-bold text-slate-900">{stats.completed}</p>
            </div>
          </div>
        </div>
        <div className="bg-white p-6 rounded-2xl border border-slate-100 shadow-sm">
          <div className="flex items-center gap-4">
            <div className="p-3 rounded-xl bg-amber-50 text-amber-600">
              <Filter className="w-6 h-6" />
            </div>
            <div>
              <p className="text-sm font-medium text-slate-500 uppercase tracking-wider">Success Rate</p>
              <p className="text-2xl font-bold text-slate-900">
                {stats.total > 0 ? Math.round((stats.completed / stats.total) * 100) : 0}%
              </p>
            </div>
          </div>
        </div>
      </div>

      {/* List Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
        {filteredLists.map((list) => {
          const totalTodos = list.todos?.length || 0;
          const completedTodos = list.todos?.filter(t => t.isCompleted).length || 0;
          const progress = totalTodos > 0 ? (completedTodos / totalTodos) * 100 : 0;

          return (
            <Link 
              key={list.id} 
              to={`/list/${list.id}`}
              className="group relative bg-white p-6 rounded-2xl border border-slate-100 shadow-sm hover:shadow-md transition-all duration-300 hover:-translate-y-1"
            >
              <div className="flex justify-between items-start mb-4">
                <div className="p-2 rounded-lg bg-slate-50 text-slate-400 group-hover:bg-blue-50 group-hover:text-blue-600 transition-colors">
                  <ListTodo className="w-5 h-5" />
                </div>
                <div className="flex items-center gap-1">
                  <button
                    type="button"
                    onClick={(e) => {
                      e.preventDefault();
                      e.stopPropagation();
                      handleToggleFavorite(list.id, !!list.isFavorite);
                    }}
                    className={`p-1 ${list.isFavorite ? 'text-amber-500' : 'text-slate-300 hover:text-amber-500'}`}
                    title={list.isFavorite ? 'Remove from favorites' : 'Add to favorites'}
                  >
                    <Star className={`w-4 h-4 ${list.isFavorite ? 'fill-current' : ''}`} />
                  </button>
                  <button
                    type="button"
                    onClick={(e) => {
                      e.preventDefault();
                      e.stopPropagation();
                      setActiveMenuListId((prev) => (prev === list.id ? null : list.id));
                    }}
                    className="p-1 text-slate-400 hover:text-slate-600"
                  >
                    <MoreVertical className="w-4 h-4" />
                  </button>
                </div>
                {activeMenuListId === list.id && (
                  <div
                    className="absolute right-6 top-12 z-10 min-w-[140px] rounded-xl border border-slate-200 bg-white shadow-lg p-1"
                    onClick={(e) => {
                      e.preventDefault();
                      e.stopPropagation();
                    }}
                  >
                    <button
                      type="button"
                      onClick={() => handleDeleteList(list.id)}
                      className="w-full rounded-lg px-3 py-2 text-left text-sm font-medium text-red-600 hover:bg-red-50"
                    >
                      Delete list
                    </button>
                  </div>
                )}
              </div>
              <h3 className="font-bold text-slate-900 mb-1 group-hover:text-blue-600 transition-colors">{list.title}</h3>
              <p className="text-sm text-slate-500 line-clamp-2 mb-6 h-10">{list.description}</p>
              
              <div className="space-y-3">
                <div className="flex justify-between items-center text-xs font-semibold text-slate-500">
                  <span>Progress</span>
                  <span>{completedTodos}/{totalTodos} tasks</span>
                </div>
                <div className="w-full h-1.5 bg-slate-100 rounded-full overflow-hidden">
                  <div 
                    className="h-full bg-blue-600 transition-all duration-500"
                    style={{ width: `${progress}%` }}
                  />
                </div>
              </div>

              <div className="mt-6 pt-4 border-t border-slate-50 flex items-center justify-between text-xs text-slate-400">
                <div className="flex items-center gap-1">
                  <Calendar className="w-3.5 h-3.5" />
                  <span>Created {list.createdAt ? new Date(list.createdAt).toLocaleDateString() : ''}</span>
                </div>
                <span className="font-medium px-2 py-0.5 rounded-full bg-slate-100 text-slate-600 max-w-[150px] truncate" title={list.ownerEmail || 'Unknown'}>
                  {list.ownerEmail || 'Unknown'}
                </span>
              </div>
            </Link>
          );
        })}
      </div>

      {/* Create List Modal */}
      {isModalOpen && createPortal(
        <div className="fixed inset-0 z-[100] flex items-center justify-center p-4 backdrop-blur-sm bg-white/5 animate-fade-in">
          <div className="bg-white w-full max-w-md rounded-2xl shadow-2xl overflow-hidden border border-slate-200">
            <div className="flex items-center justify-between px-6 py-4 border-b border-slate-100">
              <h2 className="text-lg font-bold text-slate-900">Create New List</h2>
              <button onClick={() => setIsModalOpen(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleCreateList} className="p-6 space-y-4">
              <Input
                label="List Title"
                placeholder="e.g. Project Launch, Grocery List"
                value={newList.title}
                onChange={(e) => setNewList(prev => ({ ...prev, title: e.target.value }))}
                autoFocus
              />
              <div className="space-y-1.5">
                <label className="text-sm font-medium text-slate-700">Description (Optional)</label>
                <textarea
                  className="w-full rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm transition-all focus:outline-none focus:ring-2 focus:border-blue-500 focus:ring-blue-100 min-h-[100px]"
                  placeholder="What is this list for?"
                  value={newList.description}
                  onChange={(e) => setNewList(prev => ({ ...prev, description: e.target.value }))}
                />
              </div>
              <div className="flex gap-3 pt-2">
                <Button type="button" variant="outline" className="flex-1" onClick={() => setIsModalOpen(false)}>Cancel</Button>
                <Button type="submit" className="flex-1">Create List</Button>
              </div>
            </form>
          </div>
        </div>,
        document.body
      )}
    </div>
  );
};

export default DashboardPage;
