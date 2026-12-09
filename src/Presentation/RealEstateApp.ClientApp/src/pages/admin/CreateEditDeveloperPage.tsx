import React, { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { adminService } from '../../api/services';
import { User } from '../../types';
import { getApiErrorMessage } from '../../utils/formatters';
import { Loader } from '../../components/common/Loader';
import { 
  Code, 
  ArrowLeft, 
  CheckCircle2, 
  AlertCircle 
} from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';

export const CreateEditDeveloperPage: React.FC = () => {
  const { t } = useLanguage();
  const { id } = useParams<{ id: string }>();
  const isEditing = Boolean(id);
  const navigate = useNavigate();

  const [form, setForm] = useState({
    firstName: '',
    lastName: '',
    userName: '',
    email: '',
    password: '',
    confirmPassword: '',
  });

  const [isLoading, setIsLoading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  useEffect(() => {
    if (isEditing && id) {
      const loadDeveloper = async () => {
        try {
          setIsLoading(true);
          const developers = await adminService.getDevelopers();
          const dev = developers.find((d: User) => d.id === id);
          if (dev) {
            setForm({
              firstName: '',
              lastName: '',
              userName: dev.userName || '',
              email: dev.email || '',
              password: '',
              confirmPassword: '',
            });
          }
        } catch (err: unknown) {
          logger.error("Error loading developer:", getApiErrorMessage(err));
        } finally {
          setIsLoading(false);
        }
      };
      loadDeveloper();
    }
  }, [id, isEditing]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setForm({ ...form, [e.target.name]: e.target.value });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      setIsSubmitting(true);
      setError(null);

      if (isEditing && id) {
        const payload: { userName: string; email: string; password?: string } = {
          userName: form.userName,
          email: form.email,
        };
        if (form.password) {
          payload.password = form.password;
        }
        await adminService.updateDeveloper(id, payload);
      } else {
        await adminService.createDeveloper({
          firstName: form.firstName,
          lastName: form.lastName,
          userName: form.userName,
          email: form.email,
          password: form.password,
          confirmPassword: form.confirmPassword,
        });
      }

      setSuccess(true);
      setTimeout(() => {
        navigate('/admin/developers');
      }, 1500);
    } catch (err: unknown) {
      logger.error("Error saving developer:", err);
      setError(getApiErrorMessage(err, t('admin.common.error', "Error al guardar el desarrollador.")));
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading) {
    return <Loader text={t('admin.devs.loadingData', "Cargando datos del desarrollador...")} />;
  }

  return (
    <div className="space-y-6">
      
      <div className="flex items-center gap-4 pb-4 border-b border-slate-200 dark:border-slate-800">
        <button
          onClick={() => navigate('/admin/developers')}
          className="p-2 rounded-xl hover:bg-slate-100 dark:hover:bg-slate-800 text-slate-500 dark:text-slate-400 hover:text-slate-900 dark:hover:text-white transition-colors cursor-pointer"
        >
          <ArrowLeft className="w-5 h-5" />
        </button>
        <div>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <Code className="w-6 h-6 text-royal-600 dark:text-royal-400" />
            {isEditing ? t('admin.devs.editTitle', 'Editar Desarrollador') : t('admin.devs.createTitle', 'Crear Nuevo Desarrollador')}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {isEditing
              ? t('admin.devs.editSubtitle', 'Actualiza la información del desarrollador. Deja la contraseña vacía para no cambiarla.')
              : t('admin.devs.createSubtitle', 'Registra una nueva cuenta de desarrollador para acceso a la API.')}
          </p>
        </div>
      </div>

      {success ? (
        <div className="bg-white dark:bg-slate-900 p-8 rounded-3xl border border-slate-200 dark:border-slate-800 text-center space-y-3 shadow-xl">
          <CheckCircle2 className="w-14 h-14 text-emerald-500 mx-auto" />
          <h3 className="text-xl font-bold text-slate-900 dark:text-white">
            {isEditing ? t('admin.devs.updatedSuccess', '¡Desarrollador Actualizado!') : t('admin.devs.createdSuccess', '¡Desarrollador Creado!')}
          </h3>
          <p className="text-xs text-slate-500 dark:text-slate-400">
            {t('admin.devs.redirecting', "Redirigiendo al listado de desarrolladores...")}
          </p>
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="bg-white dark:bg-slate-900 p-6 sm:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-sm space-y-4 max-w-lg">
          
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">{t('admin.admins.firstName', "Nombre")} *</label>
              <input
                type="text"
                name="firstName"
                required={!isEditing}
                placeholder="José"
                value={form.firstName}
                onChange={handleChange}
                className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
              />
            </div>
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">{t('admin.admins.lastName', "Apellido")} *</label>
              <input
                type="text"
                name="lastName"
                required={!isEditing}
                placeholder="Pérez"
                value={form.lastName}
                onChange={handleChange}
                className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">{t('admin.admins.userName', "Nombre de Usuario")} *</label>
            <input
              type="text"
              name="userName"
              required
              placeholder="dev_jose"
              value={form.userName}
              onChange={handleChange}
              className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
            />
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">{t('admin.admins.email', "Correo Electrónico")} *</label>
            <input
              type="email"
              name="email"
              required
              placeholder="dev@empresa.com"
              value={form.email}
              onChange={handleChange}
              className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">
                {t('admin.admins.password', "Contraseña")} {isEditing ? '(dejar vacío para no cambiar)' : '*'}
              </label>
              <input
                type="password"
                name="password"
                required={!isEditing}
                placeholder="••••••••"
                value={form.password}
                onChange={handleChange}
                className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
              />
            </div>
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1">
                {t('admin.admins.confirmPassword', "Confirmar Contraseña")} {isEditing ? '(dejar vacío para no cambiar)' : '*'}
              </label>
              <input
                type="password"
                name="confirmPassword"
                required={!isEditing}
                placeholder="••••••••"
                value={form.confirmPassword}
                onChange={handleChange}
                className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
              />
            </div>
          </div>

          {error && (
            <div className="flex items-center gap-2 p-3 bg-rose-50 dark:bg-rose-950/40 rounded-xl border border-rose-200 dark:border-rose-900/50">
              <AlertCircle className="w-4 h-4 text-rose-600 dark:text-rose-400 shrink-0" />
              <p className="text-xs text-rose-600 dark:text-rose-400 font-semibold">{error}</p>
            </div>
          )}

          <div className="pt-3 flex justify-end gap-2">
            <button
              type="button"
              onClick={() => navigate('/admin/developers')}
              className="px-4 py-2 rounded-xl text-xs font-bold text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 cursor-pointer"
            >
              {t('admin.common.cancel', "Cancelar")}
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="px-5 py-2 bg-royal-600 hover:bg-royal-700 disabled:opacity-50 text-white font-extrabold text-xs rounded-xl shadow-md cursor-pointer"
            >
              {isSubmitting
                ? t('admin.devs.saving', 'Guardando...')
                : isEditing
                  ? t('admin.devs.btnUpdate', 'Actualizar Desarrollador')
                  : t('admin.devs.btnCreate', 'Crear Desarrollador')}
            </button>
          </div>
        </form>
      )}
    </div>
  );
};
