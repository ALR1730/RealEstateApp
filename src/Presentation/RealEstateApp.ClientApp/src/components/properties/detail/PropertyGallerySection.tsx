import React from 'react';
import { Eye } from 'lucide-react';
import type { PropertyImage } from '../../../types';

const FALLBACK_IMAGE =
  'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80';

interface PropertyGallerySectionProps {
  images: (PropertyImage | string)[];
  description: string;
  onOpenGallery: (index: number) => void;
}

export const PropertyGallerySection: React.FC<PropertyGallerySectionProps> = ({
  images,
  description,
  onOpenGallery,
}) => {
  const firstImg = images.length > 0 ? images[0] : null;
  const mainImage = firstImg
    ? typeof firstImg === 'string'
      ? firstImg
      : firstImg.imageUrl || FALLBACK_IMAGE
    : FALLBACK_IMAGE;

  return (
    <div className="relative rounded-3xl overflow-hidden shadow-lg bg-slate-900 border border-slate-200 dark:border-slate-800">
      <div className="grid grid-cols-1 md:grid-cols-4 gap-2 aspect-[16/9] max-h-[500px] p-2 bg-slate-900">
        <div onClick={() => onOpenGallery(0)} className="md:col-span-2 relative overflow-hidden rounded-2xl cursor-pointer group">
          <img src={mainImage} alt={description} className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" />
          <div className="absolute inset-0 bg-black/20 group-hover:bg-black/0 transition-colors" />
        </div>

        <div className="hidden md:grid md:col-span-2 grid-cols-2 gap-2">
          {[1, 2, 3, 4].map((idx) => {
            const img = images[idx];
            const imgSrc = img ? (typeof img === 'string' ? img : img.imageUrl) : null;
            return (
              <div
                key={idx}
                onClick={() => onOpenGallery(idx < images.length ? idx : 0)}
                className="relative rounded-2xl overflow-hidden bg-slate-800 cursor-pointer group"
              >
                {imgSrc ? (
                  <img src={imgSrc} alt="" className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" />
                ) : (
                  <div className="w-full h-full flex items-center justify-center bg-slate-800 text-slate-500 text-xs font-semibold">RealEstateApp</div>
                )}
                {idx === 4 && images.length > 5 && (
                  <div className="absolute inset-0 bg-black/60 backdrop-blur-xs flex items-center justify-center text-white font-extrabold text-sm">
                    +{images.length - 4} fotos
                  </div>
                )}
              </div>
            );
          })}
        </div>
      </div>

      {images.length > 0 && (
        <button
          onClick={() => onOpenGallery(0)}
          className="absolute bottom-5 right-5 flex items-center gap-2 px-4 py-2 bg-slate-900/80 hover:bg-slate-900 text-white backdrop-blur-md rounded-xl text-xs font-bold shadow-xl transition-all"
        >
          <Eye className="w-4 h-4 text-emerald-400" />
          <span>Ver {images.length} Fotografías</span>
        </button>
      )}
    </div>
  );
};
