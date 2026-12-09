import { describe, it, expect, vi } from 'vitest';
import { createLogger, type LoggerSink } from '../utils/logger';

function createMockSink(): LoggerSink {
  return {
    debug: vi.fn(),
    info: vi.fn(),
    warn: vi.fn(),
    error: vi.fn(),
  };
}

describe('logger utility', () => {
  it('emite debug, info, warn y error completos en desarrollo', () => {
    const sink = createMockSink();
    const devLogger = createLogger(false, sink);

    devLogger.debug('dbg', 1);
    devLogger.info('inf', 2);
    devLogger.warn('wrn', 3);
    devLogger.error('err', { detail: 'stack' });

    expect(sink.debug).toHaveBeenCalledWith('dbg', 1);
    expect(sink.info).toHaveBeenCalledWith('inf', 2);
    expect(sink.warn).toHaveBeenCalledWith('wrn', 3);
    expect(sink.error).toHaveBeenCalledWith('err', { detail: 'stack' });
  });

  it('suprime debug, info y warn en producción y resume errores sin filtrar payloads extra', () => {
    const sink = createMockSink();
    const prodLogger = createLogger(true, sink);

    prodLogger.debug('secret debug');
    prodLogger.info('internal info');
    prodLogger.warn('internal warning');
    prodLogger.error(new Error('Fallo controlado'), { sensitivePayload: 'token' });
    prodLogger.error('Mensaje resumido', { extra: 123 });

    expect(sink.debug).not.toHaveBeenCalled();
    expect(sink.info).not.toHaveBeenCalled();
    expect(sink.warn).not.toHaveBeenCalled();
    expect(sink.error).toHaveBeenNthCalledWith(1, 'Fallo controlado');
    expect(sink.error).toHaveBeenNthCalledWith(2, 'Mensaje resumido');
  });
});
