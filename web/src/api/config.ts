import { apiClient } from './client';
import type { LocalizedString, ProfileSummary } from '../types/api';

export async function listProfiles(): Promise<ProfileSummary[]> {
  const response = await apiClient.get<ProfileSummary[]>('/api/config/profiles');
  return response.data;
}

export interface CreateProfilePayload {
  name: string;
  description: string;
}

export async function createProfile(payload: CreateProfilePayload): Promise<ProfileSummary> {
  const response = await apiClient.post<ProfileSummary>('/api/config/profiles', payload);
  return response.data;
}

export async function getLocalizationString(key: string, culture: string): Promise<LocalizedString> {
  const response = await apiClient.get<LocalizedString>('/api/localization', {
    params: { key, culture },
  });
  return response.data;
}