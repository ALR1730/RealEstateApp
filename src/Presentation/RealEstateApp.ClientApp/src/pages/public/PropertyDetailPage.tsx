import React, { useState, useEffect } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import { Property, PriceHistory } from '../../types';
import { propertiesService, favoritesService } from '../../api/services';
import { useCurrency } from '../../context/CurrencyContext';
import { Loader } from '../../components/common/Loader';
import { GalleryModal } from '../../components/properties/GalleryModal';
import { OfferModal } from '../../components/offers/OfferModal';
import { AppointmentModal } from '../../components/appointments/AppointmentModal';
import { useAuth } from '../../context/AuthContext';
import { Heart, Share2, ArrowLeft } from 'lucide-react';
import { logger } from '../../utils/logger';
import { PropertyGallerySection } from '../../components/properties/detail/PropertyGallerySection';
import { PropertyOverviewColumn } from '../../components/properties/detail/PropertyOverviewColumn';
import { PropertyAgentSidebar } from '../../components/properties/detail/PropertyAgentSidebar';

export const PropertyDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated, isClient } = useAuth();
  const { formatPrice } = useCurrency();

  const [property, setProperty] = useState<Property | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isFavorite, setIsFavorite] = useState<boolean>(false);
  const [priceHistory, setPriceHistory] = useState<PriceHistory[]>([]);
  const [refreshKey, setRefreshKey] = useState(0);
  const [galleryOpen, setGalleryOpen] = useState<boolean>(false);
  const [galleryIndex, setGalleryIndex] = useState<number>(0);
  const [offerModalOpen, setOfferModalOpen] = useState<boolean>(false);
  const [appointmentModalOpen, setAppointmentModalOpen] = useState<boolean>(false);
  const [chatOpen, setChatOpen] = useState<boolean>(false);

  useEffect(() => {
    let isMounted = true;
    const fetchPropertyDetails = async () => {
      if (!id) return;
      try {
        const data = await propertiesService.getById(id);
        if (!isMounted) return;
        setProperty(data);

        if (isAuthenticated && isClient) {
          try {
            const isFav = await favoritesService.checkIsFavorite(data.id);
            if (isMounted) setIsFavorite(isFav);
          } catch {
            // ignore
          }
        }
        try {
          const history = await propertiesService.getPriceHistory(data.id);
          if (isMounted) setPriceHistory(history);
        } catch {
          // ignore
        }
      } catch (err) {
        logger.error('Error loading property:', err);
      } finally {
        if (isMounted) setIsLoading(false);
      }
    };
    fetchPropertyDetails();
    return () => { isMounted = false; };
  }, [id, isAuthenticated, isClient, refreshKey]);

  const handleToggleFavorite = async () => {
    if (!isAuthenticated || !isClient) {
      alert('Inicia sesión como Cliente para guardar propiedades.');
      return;
    }
    if (!property) return;
    try {
      if (isFavorite) {
        await favoritesService.remove(property.id);
        setIsFavorite(false);
      } else {
        await favoritesService.add(property.id);
        setIsFavorite(true);
      }
    } catch (err) {
      logger.error('Error toggling favorite:', err);
    }
  };

  const handleShare = () => {
    if (navigator.share) {
      navigator.share({ title: `Propiedad #${property?.code} en RD$`, text: property?.description, url: window.location.href }).catch(() => {});
    } else {
      navigator.clipboard.writeText(window.location.href);
      alert('Enlace copiado al portapapeles.');
    }
  };

  if (isLoading) return <div className="py-20"><Loader text="Cargando detalles de la propiedad..." size="lg" /></div>;

  if (!property) {
    return (
      <div className="max-w-xl mx-auto py-20 text-center space-y-4">
        <h2 className="text-2xl font-bold text-slate-800 dark:text-slate-200">Propiedad no encontrada</h2>
        <p className="text-xs text-slate-500 dark:text-slate-400">El inmueble solicitado no existe o fue retirado del catálogo.</p>
        <Link to="/catalog" className="inline-block px-5 py-2 bg-brand-600 text-white font-bold text-xs rounded-xl">Volver al Catálogo</Link>
      </div>
    );
  }

  const isSold = property.status === 'Sold' || property.status === 'Vendida';
  const images = property.images || [];
  const formattedPrice = formatPrice(property.price);

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8 pb-20">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-center gap-2 text-xs font-semibold text-slate-500 dark:text-slate-400">
          <Link to="/catalog" className="hover:text-brand-600 flex items-center gap-1">
            <ArrowLeft className="w-4 h-4" />
            <span>Catálogo</span>
          </Link>
          <span>/</span>
          <span className="text-slate-900 dark:text-slate-200 font-bold">{property.propertyTypeName || 'Propiedad'}</span>
          <span>/</span>
          <span className="font-mono text-slate-400">#{property.code}</span>
        </div>

        <div className="flex items-center gap-2">
          <button onClick={handleShare} className="p-2.5 rounded-xl border border-slate-200 dark:border-slate-800 bg-white dark:bg-slate-900 text-slate-700 dark:text-slate-300 hover:bg-slate-50 dark:hover:bg-slate-800 text-xs font-bold transition-colors flex items-center gap-1.5" title="Compartir enlace">
            <Share2 className="w-4 h-4" />
            <span>Compartir</span>
          </button>
          {isClient && (
            <button onClick={handleToggleFavorite} className={`px-4 py-2.5 rounded-xl border text-xs font-bold transition-colors flex items-center gap-2 shadow-xs ${isFavorite ? 'bg-rose-50 dark:bg-rose-950/40 border-rose-200 dark:border-rose-800 text-rose-600 dark:text-rose-400' : 'bg-white dark:bg-slate-900 border-slate-200 dark:border-slate-800 text-slate-700 dark:text-slate-300 hover:text-rose-600'}`}>
              <Heart className={`w-4 h-4 ${isFavorite ? 'fill-current' : ''}`} />
              <span>{isFavorite ? 'Guardado en Favoritos' : 'Guardar en Favoritos'}</span>
            </button>
          )}
        </div>
      </div>

      <PropertyGallerySection
        images={images}
        description={property.description}
        onOpenGallery={(index) => { setGalleryIndex(index); setGalleryOpen(true); }}
      />

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
        <PropertyOverviewColumn property={property} priceHistory={priceHistory} formattedPrice={formattedPrice} />
        <PropertyAgentSidebar
          property={property}
          formattedPrice={formattedPrice}
          isSold={isSold}
          chatOpen={chatOpen}
          onOfferClick={() => {
            if (!isAuthenticated) { alert('Inicia sesión como Cliente para enviar ofertas.'); navigate('/login'); return; }
            setOfferModalOpen(true);
          }}
          onAppointmentClick={() => {
            if (!isAuthenticated) { alert('Inicia sesión para agendar una visita.'); navigate('/login'); return; }
            setAppointmentModalOpen(true);
          }}
          onChatToggle={() => {
            if (!isAuthenticated) { alert('Inicia sesión para chatear con el agente.'); navigate('/login'); return; }
            setChatOpen(!chatOpen);
          }}
        />
      </div>

      <GalleryModal isOpen={galleryOpen} onClose={() => setGalleryOpen(false)} images={images} initialIndex={galleryIndex} />
      <OfferModal isOpen={offerModalOpen} onClose={() => setOfferModalOpen(false)} property={property} onOfferSuccess={() => setRefreshKey((k) => k + 1)} />
      <AppointmentModal isOpen={appointmentModalOpen} onClose={() => setAppointmentModalOpen(false)} property={property} />
    </div>
  );
};
