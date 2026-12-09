import React from 'react';
import { Tag, Calendar, MessageSquare, Phone } from 'lucide-react';
import type { Property } from '../../../types';
import { ChatBox } from '../../chat/ChatBox';

interface PropertyAgentSidebarProps {
  property: Property;
  formattedPrice: string;
  isSold: boolean;
  chatOpen: boolean;
  onOfferClick: () => void;
  onAppointmentClick: () => void;
  onChatToggle: () => void;
}

export const PropertyAgentSidebar: React.FC<PropertyAgentSidebarProps> = ({
  property,
  formattedPrice,
  isSold,
  chatOpen,
  onOfferClick,
  onAppointmentClick,
  onChatToggle,
}) => (
  <div className="space-y-6">
    <div className="bg-white dark:bg-slate-900 rounded-3xl p-6 border border-slate-200 dark:border-slate-800 shadow-sm space-y-6 sticky top-24">
      <div className="space-y-1">
        <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400">Valor Transaccional</span>
        <p className="text-2xl sm:text-3xl font-extrabold text-slate-900 dark:text-slate-100 font-mono text-emerald-600 dark:text-emerald-400">
          {formattedPrice}
        </p>
      </div>

      <div className="space-y-2.5">
        {!isSold ? (
          <>
            <button onClick={onOfferClick} className="w-full py-3 bg-brand-600 hover:bg-brand-700 text-white font-extrabold text-xs sm:text-sm rounded-2xl shadow-lg shadow-brand-600/30 flex items-center justify-center gap-2 transition-all cursor-pointer">
              <Tag className="w-4 h-4" />
              Enviar Oferta de Compra
            </button>
            <button onClick={onAppointmentClick} className="w-full py-3 bg-slate-900 hover:bg-slate-800 text-white font-extrabold text-xs sm:text-sm rounded-2xl flex items-center justify-center gap-2 transition-all cursor-pointer">
              <Calendar className="w-4 h-4" />
              Agendar Visita Inmobiliaria
            </button>
            <button onClick={onChatToggle} className="w-full py-3 bg-indigo-50 hover:bg-indigo-100 text-royal-700 font-extrabold text-xs sm:text-sm rounded-2xl border border-indigo-200/60 flex items-center justify-center gap-2 transition-all cursor-pointer">
              <MessageSquare className="w-4 h-4" />
              {chatOpen ? 'Cerrar Chat Directo' : 'Chatear con el Agente'}
            </button>
          </>
        ) : (
          <div className="p-4 bg-rose-50 rounded-2xl border border-rose-200 text-center space-y-1">
            <span className="font-extrabold text-xs text-rose-700 uppercase tracking-wide">Propiedad Vendida</span>
            <p className="text-[11px] text-rose-600">
              Esta propiedad ya fue vendida y no admite nuevas ofertas ni solicitudes de visitas.
            </p>
          </div>
        )}
      </div>

      <div className="pt-4 border-t border-slate-100 dark:border-slate-800 space-y-3">
        <span className="text-[10px] font-extrabold uppercase tracking-widest text-slate-400">Agente Responsable</span>

        <div className="flex items-center gap-3">
          <div className="w-12 h-12 rounded-2xl bg-gradient-to-tr from-navy-800 to-slate-700 text-white flex items-center justify-center font-bold text-sm overflow-hidden shadow-md">
            {property.agentPhotoUrl ? (
              <img src={property.agentPhotoUrl} alt="" className="w-full h-full object-cover" />
            ) : (
              property.agentName ? property.agentName[0] : 'A'
            )}
          </div>
          <div className="overflow-hidden">
            <h4 className="font-bold text-slate-900 dark:text-white text-sm truncate">{property.agentName || 'Agente Inmobiliario'}</h4>
            <p className="text-xs text-slate-500 dark:text-slate-400 truncate">{property.agentEmail}</p>
          </div>
        </div>

        {property.agentPhone && (
          <div className="flex items-center gap-2 text-xs font-semibold text-slate-700 dark:text-slate-300 bg-slate-50 dark:bg-slate-800/60 p-2.5 rounded-xl border border-slate-100 dark:border-slate-700">
            <Phone className="w-4 h-4 text-brand-600 dark:text-brand-400" />
            <span>{property.agentPhone}</span>
          </div>
        )}
      </div>
    </div>

    {chatOpen && property.agentId && (
      <div className="animate-in fade-in zoom-in-95">
        <ChatBox
          propertyId={property.id}
          recipientId={property.agentId}
          recipientName={property.agentName}
          propertyCode={property.code}
        />
      </div>
    )}
  </div>
);
