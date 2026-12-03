import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { Property } from '../types';
import { propertiesService } from '../api/services';

interface CompareContextType {
  compareIds: string[];
  compareProperties: Property[];
  addToCompare: (property: Property) => void;
  removeFromCompare: (propertyId: string) => void;
  isInCompare: (propertyId: string) => boolean;
  clearCompare: () => void;
  compareCount: number;
}

const CompareContext = createContext<CompareContextType | undefined>(undefined);

const STORAGE_KEY = 'realestate_compare';
const MAX_COMPARE = 4;

export const CompareProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [compareIds, setCompareIds] = useState<string[]>(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (!saved) return [];
      const parsed: unknown = JSON.parse(saved);
      return Array.isArray(parsed)
        ? parsed.filter((item): item is string => typeof item === 'string' && item.includes('-'))
        : [];
    } catch {
      return [];
    }
  });
  const [compareProperties, setCompareProperties] = useState<Property[]>([]);

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(compareIds));
  }, [compareIds]);

  const compareIdsKey = compareIds.join(',');

  useEffect(() => {
    let active = true;
    const rehydrate = async () => {
      if (!compareIdsKey) {
        setCompareProperties([]);
        return;
      }
      try {
        const all = await propertiesService.getAll();
        if (!active) return;
        const currentIds = compareIdsKey.split(',');
        const found = all.filter((p) => currentIds.includes(p.id));
        setCompareProperties(found);
      } catch {
        if (active) setCompareProperties([]);
      }
    };
    rehydrate();
    return () => {
      active = false;
    };
  }, [compareIdsKey]);

  const addToCompare = useCallback((property: Property) => {
    setCompareIds((prev) => {
      if (prev.includes(property.id)) return prev;
      if (prev.length >= MAX_COMPARE) {
        return [...prev.slice(1), property.id];
      }
      return [...prev, property.id];
    });
    setCompareProperties((prev) => {
      if (prev.find((p) => p.id === property.id)) return prev;
      const updated = [...prev, property];
      if (updated.length > MAX_COMPARE) {
        return updated.slice(1);
      }
      return updated;
    });
  }, []);

  const removeFromCompare = useCallback((propertyId: string) => {
    setCompareIds((prev) => prev.filter((id) => id !== propertyId));
    setCompareProperties((prev) => prev.filter((p) => p.id !== propertyId));
  }, []);

  const isInCompare = useCallback(
    (propertyId: string) => compareIds.includes(propertyId),
    [compareIds]
  );

  const clearCompare = useCallback(() => {
    setCompareIds([]);
    setCompareProperties([]);
  }, []);

  return (
    <CompareContext.Provider
      value={{
        compareIds,
        compareProperties,
        addToCompare,
        removeFromCompare,
        isInCompare,
        clearCompare,
        compareCount: compareIds.length,
      }}
    >
      {children}
    </CompareContext.Provider>
  );
};

export const useCompare = (): CompareContextType => {
  const ctx = useContext(CompareContext);
  if (!ctx) throw new Error('useCompare debe usarse dentro de CompareProvider');
  return ctx;
};
