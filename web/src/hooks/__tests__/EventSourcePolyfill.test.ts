import { describe, expect, it } from 'vitest';
import { EventSourcePolyfill } from '../EventSourcePolyfill';

describe('EventSourcePolyfill dispatch', () => {
  it('delivers messages to listeners registered for the event type', () => {
    const polyfill = new EventSourcePolyfill('/autopilotHub');
    const received: string[] = [];
    polyfill.addEventListener('message', { dispatchEvent: (event: Event) => received.push((event as MessageEvent).data) } as unknown as EventTarget);

    EventSourcePolyfill.dispatch('/autopilotHub', 'message', '{"event":"AgentsUpdated"}');
    EventSourcePolyfill.dispatch('/other', 'message', 'ignored');
    EventSourcePolyfill.dispatch('/autopilotHub', 'open', 'ignored');

    expect(received).toEqual(['{"event":"AgentsUpdated"}']);
  });

  it('stops dispatching after close', () => {
    const polyfill = new EventSourcePolyfill('/autopilotHub');
    const received: string[] = [];
    polyfill.addEventListener('message', { dispatchEvent: (event: Event) => received.push((event as MessageEvent).data) } as unknown as EventTarget);

    polyfill.close();
    EventSourcePolyfill.dispatch('/autopilotHub', 'message', 'ignored');

    expect(received).toEqual([]);
  });
});