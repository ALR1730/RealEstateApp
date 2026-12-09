import React, { useState, useEffect } from 'react';
import { catalogsService } from '../../api/services';
import { Improvement } from '../../types';
import { Loader } from '../../components/common/Loader';
import { Modal } from '../../components/common/Modal';
import { Sparkles, Plus, Edit2, Trash2 } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';

export const ManageImprovementsPage: React.FC = () => {
  const { t } = useLanguage();
  const [improvements, setImprovements] = useState<Improvement[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const [modalOpen, setModalOpen] = useState(false);
  const [editingImp, setEditingImp] = useState<Improvement | null>(null);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadImprovements = async () => {
    try {
      const data = await catalogsService.getImprovements();
      setImprovements(data || []);
    } catch (err) {
      logger.error("Error loading improvements:", err);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    Promise.resolve().then(() => loadImprovements()).catch(logger.error);
  }, []);

  const handleOpenCreate = () => {
    setEditingImp(null);
    setName('');
    setDescription('');
    setModalOpen(true);
  };

  const handleOpenEdit = (imp: Improvement) => {
    setEditingImp(imp);
    setName(imp.name);
    setDescription(imp.description || '');
    setModalOpen(true);
  };

  const handleDelete = async (id: number) => {
    if (!window.confirm(t('admin.improvement.deleteConfirm', "¿Seguro que deseas eliminar esta amenidad?"))) return;
    try {
      await catalogsService.deleteImprovement(id);
      loadImprovements();
    } catch (err) {
      logger.error("Error deleting improvement:", err);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      setIsSubmitting(true);
      if (editingImp) {
        await catalogsService.updateImprovement(editingImp.id, { name, description });
      } else {
        await catalogsService.createImprovement({ name, description });
      }
      setModalOpen(false);
      loadImprovements();
    } catch (err) {
      logger.error("Error saving improvement:", err);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      
      <div className="flex justify-between items-center pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <Sparkles className="w-6 h-6 text-brand-600 dark:text-brand-400" />
            {t('admin.improvement.title', 'Mantenimiento de Amenidades y Mejoras')}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {t('admin.improvement.subtitle', 'Catálogo de características diferenciales (Piscina, Gimnasio, Planta Eléctrica, Seguridad 24/7, etc.).')}
          </p>
        </div>

        <button
          onClick={handleOpenCreate}
          className="flex items-center gap-2 px-4 py-2 bg-brand-600 hover:bg-brand-700 text-white font-bold text-xs rounded-xl shadow-md transition-all"
        >
          <Plus className="w-4 h-4" />
          <span>{t('admin.improvement.new', 'Nueva Amenidad')}</span>
        </button>
      </div>

      {isLoading ? (
        <Loader text={t('admin.improvement.loading', 'Cargando catálogo de amenidades...')} />
      ) : (
        <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 overflow-hidden shadow-xs">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 dark:bg-slate-800/70 text-slate-700 dark:text-slate-300 font-extrabold uppercase tracking-wider border-b border-slate-200 dark:border-slate-800">
                  <th className="py-3.5 px-4">{t('admin.improvement.colName', 'Amenidad / Mejora')}</th>
                  <th className="py-3.5 px-4">{t('admin.propType.colDesc', 'Descripción')}</th>
                  <th className="py-3.5 px-4 text-right">{t('admin.common.actions', 'Acciones')}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                {improvements.map((imp) => (
                  <tr key={imp.id} className="hover:bg-slate-50/80 dark:hover:bg-slate-800/40 transition-colors">
                    <td className="py-3 px-4 font-bold text-slate-900 dark:text-white">
                      {imp.name}
                    </td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-300 max-w-sm truncate">
                      {imp.description || t('admin.propType.noDesc', 'Sin descripción')}
                    </td>
                    <td className="py-3 px-4 text-right space-x-1">
                      <button
                        onClick={() => handleOpenEdit(imp)}
                        className="p-2 text-slate-600 dark:text-slate-400 hover:text-brand-600 dark:hover:text-brand-400 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-lg transition-colors"
                        title={t('admin.common.edit', 'Editar')}
                      >
                        <Edit2 className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => handleDelete(imp.id)}
                        className="p-2 text-rose-500 hover:text-rose-700 hover:bg-rose-50 dark:hover:bg-rose-950/40 rounded-lg transition-colors"
                        title={t('admin.common.delete', 'Eliminar')}
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {modalOpen && (
        <Modal
          isOpen={modalOpen}
          onClose={() => setModalOpen(false)}
          title={editingImp ? t('admin.improvement.editTitle', 'Editar Amenidad') : t('admin.improvement.createTitle', 'Crear Nueva Amenidad')}
        >
          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase mb-1">{t('admin.propType.nameLabel', 'Nombre *')}</label>
              <input
                type="text"
                required
                placeholder={t('admin.improvement.namePlaceholder', 'Ej: Piscina Infinity, Gimnasio, Ascensor...')}
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="w-full px-3 py-2 text-xs rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-white focus:ring-2 focus:ring-brand-500"
              />
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase mb-1">{t('admin.propType.descLabel', 'Descripción')}</label>
              <textarea
                rows={3}
                placeholder={t('admin.improvement.descPlaceholder', 'Descripción de la mejora o amenidad...')}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                className="w-full px-3 py-2 text-xs rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-white focus:ring-2 focus:ring-brand-500"
              />
            </div>

            <div className="pt-3 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="px-4 py-2 rounded-xl text-xs font-bold text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800"
              >
                {t('admin.common.cancel', 'Cancelar')}
              </button>
              <button
                type="submit"
                disabled={isSubmitting || !name.trim()}
                className="px-5 py-2 bg-brand-600 hover:bg-brand-700 disabled:opacity-50 text-white font-extrabold text-xs rounded-xl shadow-md"
              >
                {isSubmitting ? t('admin.common.saving', 'Guardando...') : t('admin.improvement.save', 'Guardar Amenidad')}
              </button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
};
