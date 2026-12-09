import React, { useState, useEffect, useCallback } from 'react';
import { useParams, Link } from 'react-router-dom';
import { documentsService, propertiesService } from '../../api/services';
import { PropertyDocument, Property, DOCUMENT_TYPES } from '../../types';
import { formatDate, getApiErrorMessage } from '../../utils/formatters';
import { Loader } from '../../components/common/Loader';
import { useLanguage } from '../../context/LanguageContext';
import { FileText, Upload, Trash2, ArrowLeft, File, Download, Image as ImageIcon, Building2 } from 'lucide-react';
import { logger } from '../../utils/logger';

function formatSize(bytes: number): string {
  if (bytes >= 1024 * 1024) return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  if (bytes >= 1024) return `${Math.round(bytes / 1024)} KB`;
  return `${bytes} B`;
}

export const AgentDocumentsPage: React.FC = () => {
  const { t } = useLanguage();
  const { propertyId } = useParams<{ propertyId: string }>();
  const pid = propertyId || '';

  const [documents, setDocuments] = useState<PropertyDocument[]>([]);
  const [property, setProperty] = useState<Property | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const [documentType, setDocumentType] = useState<string>(DOCUMENT_TYPES[0]);
  const [file, setFile] = useState<File | null>(null);
  const [isUploading, setIsUploading] = useState(false);

  const loadAll = useCallback(async () => {
    try {
      const [docs, propData] = await Promise.all([
        documentsService.getByProperty(pid),
        propertiesService.getMyProperties(),
      ]);
      setDocuments(docs || []);
      if (propData && propData.length) {
        setProperty(propData.find((p: Property) => p.id === pid) || null);
      }
    } catch (err: unknown) {
      logger.error("Error loading documents:", getApiErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [pid]);

  useEffect(() => {
    let isMounted = true;
    Promise.resolve().then(() => {
      if (isMounted) {
        loadAll();
      }
    });
    return () => {
      isMounted = false;
    };
  }, [loadAll]);

  const handleUpload = async () => {
    if (!file) {
      alert(t('agent.docs.selectFileAlert', "Selecciona un archivo para subir."));
      return;
    }
    try {
      setIsUploading(true);
      await documentsService.upload(pid, documentType, file);
      setFile(null);
      await loadAll();
    } catch (err: unknown) {
      logger.error("Error uploading document:", err);
      alert(getApiErrorMessage(err, "Error al subir el documento."));
    } finally {
      setIsUploading(false);
    }
  };

  const handleDelete = async (doc: PropertyDocument) => {
    if (!window.confirm(`${t('agent.docs.deleteConfirm', '¿Eliminar este documento? Esta acción no se puede deshacer.')} (${doc.originalFileName})`)) return;
    try {
      await documentsService.remove(doc.id);
      await loadAll();
    } catch (err: unknown) {
      logger.error("Error deleting document:", err);
      alert(getApiErrorMessage(err, "Error al eliminar el documento."));
    }
  };

  if (isLoading) return <Loader text={t('agent.docs.loading', "Cargando documentos de la propiedad...")} />;

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <Link
            to="/agent/properties"
            className="inline-flex items-center gap-1 text-[11px] font-bold text-slate-400 hover:text-slate-700 dark:hover:text-slate-200 mb-2 transition-colors"
          >
            <ArrowLeft className="w-3.5 h-3.5" />
            {t('agent.docs.backToProperties', "Volver a Mis Propiedades")}
          </Link>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <FileText className="w-6 h-6 text-brand-600 dark:text-brand-400" />
            {t('agent.docs.title', "Documentos Legales")}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {property ? (
              <>
                <Building2 className="inline w-3.5 h-3.5 mr-1" />
                {property.name || t('agent.avm.property', 'Inmueble')} · <span className="font-mono">#{property.code}</span>
              </>
            ) : (
              `${t('agent.avm.property', 'Inmueble')} #${pid}`
            )}
          </p>
        </div>
      </div>

      {/* Upload Card */}
      <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs p-6 space-y-4">
        <h3 className="text-sm font-extrabold text-slate-800 dark:text-white flex items-center gap-2">
          <Upload className="w-4 h-4 text-emerald-600 dark:text-emerald-400" />
          {t('agent.docs.uploadTitle', "Subir Nueva Documentación")}
        </h3>
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div>
            <label className="block text-[11px] font-extrabold uppercase tracking-wider text-slate-500 dark:text-slate-400 mb-1.5">
              {t('agent.docs.docType', "Tipo de Documento")}
            </label>
            <select
              value={documentType}
              onChange={(e) => setDocumentType(e.target.value)}
              className="w-full rounded-xl border border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-800 px-3 py-2.5 text-sm font-semibold text-slate-700 dark:text-slate-200 focus:border-brand-500 focus:ring-1 focus:ring-brand-500 focus:outline-none"
            >
              {DOCUMENT_TYPES.map((tVal) => (
                <option key={tVal} value={tVal}>{tVal}</option>
              ))}
            </select>
          </div>
          <div className="sm:col-span-2">
            <label className="block text-[11px] font-extrabold uppercase tracking-wider text-slate-500 dark:text-slate-400 mb-1.5">
              {t('agent.docs.fileLabel', "Archivo (PDF, imagen u otro · máx 10 MB)")}
            </label>
            <div className="flex flex-col sm:flex-row gap-3">
              <div className="flex-1">
                <label className="flex-1 cursor-pointer flex items-center gap-2 rounded-xl border-2 border-dashed border-slate-200 dark:border-slate-700 bg-slate-50 dark:bg-slate-800 hover:bg-slate-100 dark:hover:bg-slate-700/60 hover:border-brand-300 dark:hover:border-brand-500 px-4 py-2.5 transition-colors">
                  <File className="w-4 h-4 text-slate-400 shrink-0" />
                  <span className="text-sm font-semibold text-slate-600 dark:text-slate-300 truncate">
                    {file ? file.name : t('agent.docs.chooseFile', 'Elegir archivo...')}
                  </span>
                  <input
                    type="file"
                    className="hidden"
                    onChange={(e) => setFile(e.target.files?.[0] || null)}
                  />
                </label>
              </div>
              <button
                onClick={handleUpload}
                disabled={isUploading}
                className="inline-flex items-center justify-center gap-1.5 px-5 py-2.5 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 disabled:cursor-not-allowed text-white rounded-xl font-bold text-xs shadow-md transition-all"
              >
                <Upload className="w-4 h-4" />
                {isUploading ? t('agent.docs.uploading', 'Subiendo...') : t('agent.docs.btnUpload', 'Subir Documento')}
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* Documents List */}
      {documents.length === 0 ? (
        <div className="bg-white dark:bg-slate-900 rounded-3xl p-12 text-center border border-slate-200 dark:border-slate-800 space-y-2">
          <FileText className="w-12 h-12 text-slate-300 dark:text-slate-600 mx-auto" />
          <h3 className="text-base font-bold text-slate-800 dark:text-white">{t('agent.docs.emptyTitle', "Sin documentos registrados")}</h3>
          <p className="text-xs text-slate-500 dark:text-slate-400 max-w-sm mx-auto">
            {t('agent.docs.emptySubtitle', "Sube títulos de propiedad, contratos, certificaciones o cartas de pre-aprobación para tener el expediente completo.")}
          </p>
        </div>
      ) : (
        <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 overflow-hidden shadow-xs">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 dark:bg-slate-800/70 text-slate-700 dark:text-slate-300 font-extrabold uppercase tracking-wider border-b border-slate-200 dark:border-slate-800">
                  <th className="py-3.5 px-4">{t('agent.docs.colPreview', "Vista Previa")}</th>
                  <th className="py-3.5 px-4">{t('agent.docs.colFile', "Archivo")}</th>
                  <th className="py-3.5 px-4">{t('agent.docs.colType', "Tipo")}</th>
                  <th className="py-3.5 px-4">{t('agent.docs.colSize', "Tamaño")}</th>
                  <th className="py-3.5 px-4">{t('agent.docs.colUploaded', "Subido el")}</th>
                  <th className="py-3.5 px-4 text-right">{t('agent.docs.colActions', "Acciones")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                {documents.map((doc) => (
                  <tr key={doc.id} className="hover:bg-slate-50/80 dark:hover:bg-slate-800/40 transition-colors">
                    <td className="py-3 px-4">
                      {doc.isImage ? (
                        <img
                          src={doc.fileUrl}
                          alt={doc.originalFileName}
                          className="w-12 h-12 rounded-xl object-cover border border-slate-200 dark:border-slate-700"
                        />
                      ) : (
                        <div className="w-12 h-12 rounded-xl bg-brand-50 dark:bg-brand-950/40 border border-brand-100 dark:border-brand-800/60 flex items-center justify-center">
                          <ImageIcon className="w-5 h-5 text-brand-500" />
                        </div>
                      )}
                    </td>
                    <td className="py-3 px-4">
                      <span className="font-bold text-slate-800 dark:text-slate-200">{doc.originalFileName}</span>
                      <p className="text-[10px] text-slate-400 dark:text-slate-500">{doc.contentType}</p>
                    </td>
                    <td className="py-3 px-4">
                      <span className="inline-flex items-center px-2.5 py-1 bg-slate-100 dark:bg-slate-800 text-slate-600 dark:text-slate-300 font-bold rounded-lg text-[10px]">
                        {doc.documentType}
                      </span>
                    </td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-400 font-medium">{formatSize(doc.sizeBytes)}</td>
                    <td className="py-3 px-4 text-slate-600 dark:text-slate-400 font-medium">{formatDate(doc.uploadedAt)}</td>
                    <td className="py-3 px-4 text-right space-x-1">
                      <a
                        href={doc.fileUrl}
                        target="_blank"
                        rel="noreferrer"
                        className="inline-flex p-2 text-slate-600 dark:text-slate-400 hover:text-brand-600 dark:hover:text-brand-400 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-lg transition-colors"
                        title={t('agent.docs.openDoc', "Abrir Documento")}
                      >
                        <Download className="w-4 h-4" />
                      </a>
                      <button
                        onClick={() => handleDelete(doc)}
                        className="p-2 text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/30 rounded-lg transition-colors"
                        title={t('agent.docs.deleteDoc', "Eliminar Documento")}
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
    </div>
  );
};