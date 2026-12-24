import { useEffect, useRef } from 'react';
import { EventSource } from './signalr';

export interface UseSignalRConfig {
  url: string;
  onMessage: (raw: unknown) => void;
}

interface EventSourceLike {
  onopen: (() => void) | null;
  onmessage: ((event: MessageEvent<string>) => void) | null;
  onerror: ((event: Event) => void) | null;
  close: () => void;
}

export function useSignalR({ url, onMessage }: UseSignalRConfig): { connected: boolean; reconnectAttempts: number } {
  const eventSourceRef = useRef<EventSourceLike | null>(null);
  const callbackRef = useRef(onMessage);
  callbackRef.current = onMessage;

  useEffect(() => {
    const source = new EventSource(url) as unknown as EventSourceLike;
    eventSourceRef.current = source;

    source.onopen = () => {
      console.info('[signalr] connected');
    };

    source.onmessage = (event: MessageEvent<string>) => {
      try {
        callbackRef.current(JSON.parse(event.data));
      } catch (error) {
        console.error('[signalr] failed to parse message', event.data, error);
      }
    };

    source.onerror = () => {
      console.warn('[signalr] connection error; reconnecting automatically');
    };

    return () => {
      source.close();
      eventSourceRef.current = null;
    };
  }, [url]);

  return { connected: Boolean(eventSourceRef.current), reconnectAttempts: 0 };
}