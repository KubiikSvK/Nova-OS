export class EventSourcePolyfill {
  private static listeners = new Map<string, Set<EventTarget>>();

  constructor(public readonly url: string) {
    EventSourcePolyfill.listeners.set(url, new Set());
  }

  addEventListener(type: string, listener: EventTarget): void {
    const key = `${this.url}:${type}`;
    const set = EventSourcePolyfill.listeners.get(key) ?? new Set<EventTarget>();
    set.add(listener);
    EventSourcePolyfill.listeners.set(key, set);
  }

  removeEventListener(type: string, listener: EventTarget): void {
    const key = `${this.url}:${type}`;
    EventSourcePolyfill.listeners.get(key)?.delete(listener);
  }

  close(): void {
    const prefix = `${this.url}:`;
    for (const key of EventSourcePolyfill.listeners.keys()) {
      if (key.startsWith(prefix)) EventSourcePolyfill.listeners.delete(key);
    }
  }

  static dispatch(url: string, type: string, data: string): void {
    const set = EventSourcePolyfill.listeners.get(`${url}:${type}`);
    if (!set) return;
    const event = { data, type } as unknown as MessageEvent<string>;
    for (const listener of set) {
      (listener as EventTarget).dispatchEvent(event);
    }
  }
}