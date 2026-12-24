import { EventSourcePolyfill } from './EventSourcePolyfill';

export const EventSource =
  typeof window !== 'undefined' && 'EventSource' in window ? window.EventSource : EventSourcePolyfill;

export interface SignalRConnection {
  url: string;
  onmessage: ((event: MessageEvent<string>) => void) | null;
  onerror: ((event: Event) => void) | null;
  onopen: (() => void) | null;
  close: () => void;
}

export function connect(url: string): SignalRConnection {
  const es = new EventSource(url);
  return {
    url,
    onmessage: null,
    onerror: null,
    onopen: null,
    close: () => es.close(),
  };
}