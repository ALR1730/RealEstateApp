import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { renderHook, act, waitFor } from '@testing-library/react';
import { NotificationProvider, useNotifications } from '../context/NotificationContext';

type EventHandler = (data: Record<string, unknown>) => void;

interface MockHubConnection {
  start: ReturnType<typeof vi.fn>;
  stop: ReturnType<typeof vi.fn>;
  on: ReturnType<typeof vi.fn>;
  handlers: Record<string, EventHandler>;
}

const builtConnections: MockHubConnection[] = [];
const deferredStarts: Array<() => void> = [];

vi.mock('../context/AuthContext', () => ({
  useAuth: () => ({ token: 'mock-jwt-token', isAuthenticated: true }),
}));

vi.mock('@microsoft/signalr', () => {
  class MockHubConnectionBuilder {
    withUrl() {
      return this;
    }
    withAutomaticReconnect() {
      return this;
    }
    build() {
      const handlers: Record<string, EventHandler> = {};
      const conn: MockHubConnection = {
        handlers,
        on: vi.fn((eventName: string, handler: EventHandler) => {
          handlers[eventName] = handler;
        }),
        start: vi.fn(
          () =>
            new Promise<void>((resolve) => {
              deferredStarts.push(resolve);
            }),
        ),
        stop: vi.fn().mockResolvedValue(undefined),
      };
      builtConnections.push(conn);
      return conn;
    }
  }

  return {
    HubConnectionBuilder: MockHubConnectionBuilder,
  };
});

describe('NotificationContext SignalR StrictMode safety', () => {
  beforeEach(() => {
    builtConnections.length = 0;
    deferredStarts.length = 0;
    vi.clearAllMocks();
  });

  const wrapper: React.FC<{ children: React.ReactNode }> = ({ children }) => (
    <NotificationProvider>{children}</NotificationProvider>
  );

  it('detiene conexiones huérfanas si se desmonta antes de resolver start() (StrictMode)', async () => {
    const { unmount } = renderHook(() => useNotifications(), { wrapper });

    expect(builtConnections).toHaveLength(2);
    unmount();

    expect(builtConnections[0].stop).toHaveBeenCalledTimes(1);
    expect(builtConnections[1].stop).toHaveBeenCalledTimes(1);

    await act(async () => {
      deferredStarts.forEach((resolve) => resolve());
      await Promise.resolve();
    });

    expect(builtConnections[0].stop).toHaveBeenCalledTimes(2);
    expect(builtConnections[1].stop).toHaveBeenCalledTimes(2);
  });

  it('genera IDs únicos mediante crypto.randomUUID() al recibir notificaciones', async () => {
    const { result } = renderHook(() => useNotifications(), { wrapper });

    await act(async () => {
      deferredStarts.forEach((resolve) => resolve());
      await Promise.resolve();
    });

    await waitFor(() => {
      expect(result.current.notificationHubConnection).not.toBeNull();
    });

    act(() => {
      builtConnections[0].handlers.ReceiveNotification?.({
        title: 'Nueva oferta',
        message: 'RD$ 8,500,000',
        type: 'success',
      });
    });

    expect(result.current.notifications).toHaveLength(1);
    expect(result.current.notifications[0].id).toMatch(
      /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i,
    );
  });
});
