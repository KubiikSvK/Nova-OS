import { describe, expect, it } from 'vitest';
import { AxiosError, AxiosHeaders } from 'axios';
import { apiClient } from '../client';

type RejectionHandler = (error: unknown) => Promise<never>;

const getRejectionHandler = (): RejectionHandler => {
  const handlers = apiClient.interceptors.response.handlers ?? [];
  const handler = handlers.find((h) => typeof h.rejected === 'function');
  const rejected = handler?.rejected;
  if (typeof rejected !== 'function') throw new Error('response rejection handler missing');
  return rejected as RejectionHandler;
};

const makeError = (data: unknown): AxiosError =>
  new AxiosError(
    'Request failed',
    'ERR_BAD_REQUEST',
    { headers: new AxiosHeaders() },
    { headers: new AxiosHeaders() },
    {
      status: 404,
      statusText: 'Not Found',
      data,
      headers: new AxiosHeaders(),
      config: { headers: new AxiosHeaders() },
    },
  );

describe('api client error normalization', () => {
  it('normalizes server errors into ApiError objects', async () => {
    const error = makeError({ code: 'NOT_FOUND', message: 'Missing' });

    await expect(getRejectionHandler()(error)).rejects.toEqual(
      expect.objectContaining({ code: 'NOT_FOUND', message: 'Missing' }),
    );
  });

  it('normalizes network errors', async () => {
    const error = new AxiosError('ECONNREFUSED', 'ECONNABORTED');

    await expect(getRejectionHandler()(error)).rejects.toEqual(
      expect.objectContaining({ code: 'NETWORK_ERROR' }),
    );
  });
});