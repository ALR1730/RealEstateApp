export interface LoggerSink {
  debug: (...args: unknown[]) => void;
  info: (...args: unknown[]) => void;
  warn: (...args: unknown[]) => void;
  error: (...args: unknown[]) => void;
}

export function createLogger(
  isProd: boolean = import.meta.env.PROD,
  sink: LoggerSink = console,
): LoggerSink {
  return {
    debug: (...args: unknown[]): void => {
      if (!isProd) {
        sink.debug(...args);
      }
    },
    info: (...args: unknown[]): void => {
      if (!isProd) {
        sink.info(...args);
      }
    },
    warn: (...args: unknown[]): void => {
      if (!isProd) {
        sink.warn(...args);
      }
    },
    error: (...args: unknown[]): void => {
      if (!isProd) {
        sink.error(...args);
        return;
      }

      if (args.length > 0) {
        const first = args[0];
        const summary = first instanceof Error ? first.message : String(first);
        sink.error(summary);
      }
    },
  };
}

export const logger: LoggerSink = createLogger();
