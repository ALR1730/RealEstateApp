import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { adminService } from '../../api/services';
import { Badge } from '../../components/common/Badge';
import { Loader } from '../../components/common/Loader';
import { User } from '../../types';
import { getApiErrorMessage } from '../../utils/formatters';
import { 
  ShieldCheck, 
  CheckCircle, 
  XCircle, 
  Plus, 
  Search 
} from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';

interface AdminUser extends User {
  isActive?: boolean;
}

export const ManageAdminsPage: React.FC = () => {
  const { t } = useLanguage();
  const navigate = useNavigate();
  const [admins, setAdmins] = useState<AdminUser[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [search, setSearch] = useState('');

  const loadAdmins = async () => {
    try {
      const data = await adminService.getAdmins();
      setAdmins(data || []);
    } catch (err: unknown) {
      logger.error("Error loading admins:", getApiErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    Promise.resolve().then(() => loadAdmins()).catch(logger.error);
  }, []);

  const handleToggleStatus = async (userId: string, currentStatus: boolean) => {
    try {
      await adminService.toggleAdminStatus(userId, !currentStatus);
      loadAdmins();
    } catch (err: unknown) {
      logger.error("Error toggling admin status:", getApiErrorMessage(err));
    }
  };

  const filtered = admins.filter((a) => {
    const term = search.toLowerCase();
    return (
      (a.userName && a.userName.toLowerCase().includes(term)) ||
      (a.email && a.email.toLowerCase().includes(term))
    );
  });

  return (
    <div className="space-y-6">
      
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <ShieldCheck className="w-6 h-6 text-royal-600 dark:text-indigo-400" />
            {t('admin.admins.title', "Administración de Administradores")}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {t('admin.admins.subtitle', "Gestión de cuentas de administradores del sistema, activación/inactivación y creación.")}
          </p>
        </div>

        <div className="flex items-center gap-3">
          <div className="w-56">
            <div className="relative">
              <Search className="w-4 h-4 absolute left-3 top-2.5 text-slate-400 dark:text-slate-500" />
              <input
                type="text"
                placeholder={t('admin.admins.searchPlaceholder', "Buscar admin...")}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                className="w-full pl-9 pr-3 py-2 text-xs rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white placeholder:text-slate-400 dark:placeholder:text-slate-500"
              />
            </div>
          </div>

          <button
            onClick={() => navigate('/admin/admins/create')}
            className="flex items-center gap-1.5 px-4 py-2 bg-slate-900 dark:bg-brand-600 hover:bg-slate-800 dark:hover:bg-brand-500 text-white font-bold text-xs rounded-xl shadow-md transition-all cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>{t('admin.admins.newAdmin', "Nuevo Admin")}</span>
          </button>
        </div>
      </div>

      {isLoading ? (
        <Loader text={t('admin.admins.loading', "Cargando listado de administradores...")} />
      ) : (
        <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 overflow-hidden shadow-xs">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 dark:bg-slate-800/70 text-slate-700 dark:text-slate-300 font-extrabold uppercase tracking-wider border-b border-slate-200 dark:border-slate-800">
                  <th className="py-3.5 px-4">{t('admin.admins.colUser', "Usuario")}</th>
                  <th className="py-3.5 px-4">{t('admin.admins.colEmail', "Correo")}</th>
                  <th className="py-3.5 px-4">{t('admin.admins.colPhone', "Teléfono")}</th>
                  <th className="py-3.5 px-4">{t('admin.admins.colStatus', "Estado")}</th>
                  <th className="py-3.5 px-4 text-right">{t('admin.admins.colActions', "Acciones")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                {filtered.map((admin) => (
                  <tr key={admin.id} className="hover:bg-slate-50/80 dark:hover:bg-slate-800/40 transition-colors">
                    <td className="py-3 px-4 font-bold text-slate-900 dark:text-white">
                      @{admin.userName}
                    </td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-300">
                      {admin.email}
                    </td>
                    <td className="py-3 px-4 text-slate-500 dark:text-slate-400 font-mono">
                      {admin.phoneNumber || 'N/A'}
                    </td>
                    <td className="py-3 px-4">
                      <Badge status={admin.isActive ? 'Active' : 'Inactive'} />
                    </td>
                    <td className="py-3 px-4 text-right">
                      <button
                        onClick={() => handleToggleStatus(admin.id, admin.isActive ?? false)}
                        className={`inline-flex items-center gap-1 px-2.5 py-1.5 rounded-xl font-bold text-xs transition-all cursor-pointer ${
                          admin.isActive
                            ? 'bg-amber-50 dark:bg-amber-950/40 text-amber-700 dark:text-amber-300 hover:bg-amber-100 dark:hover:bg-amber-900/50 border border-amber-200 dark:border-amber-800/50'
                            : 'bg-emerald-50 dark:bg-emerald-950/40 text-emerald-700 dark:text-emerald-300 hover:bg-emerald-100 dark:hover:bg-emerald-900/50 border border-emerald-200 dark:border-emerald-800/50'
                        }`}
                        title={admin.isActive ? t('admin.admins.deactivate', 'Inactivar Administrador') : t('admin.admins.activate', 'Activar Administrador')}
                      >
                        {admin.isActive ? <XCircle className="w-3.5 h-3.5" /> : <CheckCircle className="w-3.5 h-3.5" />}
                        <span>{admin.isActive ? t('admin.admins.deactivate', 'Inactivar') : t('admin.admins.activate', 'Activar')}</span>
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
};
