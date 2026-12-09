import React, { useState, useEffect } from 'react';
import { reviewsService } from '../../api/services';
import { Review } from '../../types';
import { formatDate } from '../../utils/formatters';
import { StarRating } from '../../components/common/StarRating';
import { Loader } from '../../components/common/Loader';
import { Star } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';

export const AdminReviewsPage: React.FC = () => {
  const { t, language } = useLanguage();
  const [reviews, setReviews] = useState<Review[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      try {
        const data = await reviewsService.getAll();
        setReviews(data || []);
      } catch (err) {
        logger.error("Error loading reviews:", err);
      } finally {
        setIsLoading(false);
      }
    };
    load();
  }, []);

  const average = reviews.length
    ? reviews.reduce((acc, r) => acc + r.rating, 0) / reviews.length
    : 0;

  if (isLoading) return <Loader text={t('admin.reviews.loading', "Cargando reseñas de agentes...")} />;

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <Star className="w-6 h-6 text-amber-500" />
            {t('admin.reviews.title', "Reseñas de Agentes")}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {t('admin.reviews.subtitle', "Calificaciones y comentarios de clientes tras completar transacciones.")}
          </p>
        </div>
        <div className="flex items-center gap-2 bg-white dark:bg-slate-900 rounded-2xl border border-slate-200 dark:border-slate-800 px-4 py-2.5 shadow-xs">
          <StarRating value={average} size="sm" showValue />
          <span className="text-xs font-bold text-slate-600 dark:text-slate-300">
            {reviews.length} {reviews.length === 1 ? t('admin.reviews.reviewSingle', "reseña") : t('admin.reviews.countSuffix', "reseñas")}
          </span>
        </div>
      </div>

      {reviews.length === 0 ? (
        <div className="bg-white dark:bg-slate-900 rounded-3xl p-12 text-center border border-slate-200 dark:border-slate-800 space-y-2">
          <Star className="w-12 h-12 text-slate-300 dark:text-slate-600 mx-auto" />
          <h3 className="text-base font-bold text-slate-800 dark:text-white">{t('admin.reviews.emptyTitle', "Aún no hay reseñas registradas")}</h3>
          <p className="text-xs text-slate-500 dark:text-slate-400 max-w-sm mx-auto">
            {t('admin.reviews.emptyDesc', "Cuando los clientes califiquen a sus agentes tras una compra, aparecerán aquí.")}
          </p>
        </div>
      ) : (
        <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 overflow-hidden shadow-xs">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 dark:bg-slate-800/60 text-slate-700 dark:text-slate-300 font-extrabold uppercase tracking-wider border-b border-slate-200 dark:border-slate-700">
                  <th className="py-3.5 px-4">{t('admin.reviews.colClient', "Cliente")}</th>
                  <th className="py-3.5 px-4">{t('admin.reviews.colProperty', "Propiedad")}</th>
                  <th className="py-3.5 px-4">{t('admin.reviews.colRating', "Calificación")}</th>
                  <th className="py-3.5 px-4">{t('admin.reviews.colComment', "Comentario")}</th>
                  <th className="py-3.5 px-4">{t('admin.reviews.colDate', "Fecha")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                {reviews.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-50/80 dark:hover:bg-slate-800/40 transition-colors">
                    <td className="py-3 px-4">
                      <span className="font-bold text-slate-800 dark:text-white">{r.clientName || r.clientId}</span>
                      <p className="text-[10px] text-slate-400">{r.clientEmail}</p>
                    </td>
                    <td className="py-3 px-4">
                      <span className="font-mono font-bold text-slate-700 dark:text-slate-300">#{r.propertyCode || r.propertyId}</span>
                      <p className="text-[11px] text-slate-500 dark:text-slate-400 truncate max-w-xs">{r.propertyName}</p>
                    </td>
                    <td className="py-3 px-4">
                      <StarRating value={r.rating} size="sm" />
                    </td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-300 max-w-md">{r.comment || t('admin.reviews.noComment', '—')}</td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-400 font-medium">{formatDate(r.created, language === 'en' ? 'en-US' : 'es-DO')}</td>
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