import React, { createContext, useContext, useState, useCallback, useEffect } from 'react';
import esDictionaryData from '../i18n/es.json';

export type Language = 'es' | 'en';

export interface LanguageContextType {
  language: Language;
  toggleLanguage: () => void;
  setLanguage: (lang: Language) => void;
  t: (key: string, fallback?: string) => string;
}

type TranslationDictionary = Record<string, string>;

const STORAGE_KEY = 'realestate_language';
const esDictionary: TranslationDictionary = esDictionaryData;
let cachedEnDictionary: TranslationDictionary | null = null;

const LanguageContext = createContext<LanguageContextType | undefined>(undefined);

export const LanguageProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [language, setLanguageState] = useState<Language>(() => {
    const saved = localStorage.getItem(STORAGE_KEY);
    return saved === 'en' || saved === 'es' ? saved : 'es';
  });

  const [enDictionary, setEnDictionary] = useState<TranslationDictionary | null>(() => cachedEnDictionary);

  useEffect(() => {
    document.documentElement.lang = language;
    if (language !== 'en' || enDictionary) {
      return;
    }

    let active = true;
    import('../i18n/en.json')
      .then((module) => {
        const loaded = module.default as TranslationDictionary;
        cachedEnDictionary = loaded;
        if (active) {
          setEnDictionary(loaded);
        }
      })
      .catch(() => {
        // fallback seamlessly to base Spanish dictionary
      });

    return () => {
      active = false;
    };
  }, [language, enDictionary]);

  const setLanguage = useCallback((lang: Language) => {
    setLanguageState(lang);
    localStorage.setItem(STORAGE_KEY, lang);
  }, []);

  const toggleLanguage = useCallback(() => {
    setLanguageState((prev) => {
      const next: Language = prev === 'es' ? 'en' : 'es';
      localStorage.setItem(STORAGE_KEY, next);
      return next;
    });
  }, []);

  const activeDictionary = language === 'en' && enDictionary ? enDictionary : esDictionary;

  const t = useCallback(
    (key: string, fallback?: string): string => {
      if (activeDictionary[key] !== undefined) {
        return activeDictionary[key];
      }
      if (esDictionary[key] !== undefined) {
        return esDictionary[key];
      }
      return fallback ?? key;
    },
    [activeDictionary],
  );

  return (
    <LanguageContext.Provider value={{ language, toggleLanguage, setLanguage, t }}>
      {children}
    </LanguageContext.Provider>
  );
};

export const useLanguage = (): LanguageContextType => {
  const ctx = useContext(LanguageContext);
  if (!ctx) {
    throw new Error('useLanguage debe usarse dentro de un LanguageProvider');
  }
  return ctx;
};
