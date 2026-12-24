import { Platform } from 'react-native';
import * as SecureStore from 'expo-secure-store';
import type { ApiClient, AuthUser, NativeResumeFile, Profile } from './types';

const defaultApiBaseUrl = Platform.OS === 'web'
  ? typeof window !== 'undefined' && window.location.protocol === 'https:'
    ? 'https://127.0.0.1:7071'
    : 'http://127.0.0.1:7071'
  : 'http://10.0.2.2:7071';
const baseUrl = (process.env.EXPO_PUBLIC_API_BASE_URL ?? defaultApiBaseUrl).replace(/\/$/, '');
const tokenKey = 'matchmaking.auth.token';
let inMemoryToken: string | null = null;

async function getToken(): Promise<string | null> {
  if (inMemoryToken) return inMemoryToken;
  if (Platform.OS === 'web') {
    inMemoryToken = typeof window === 'undefined' ? null : window.localStorage.getItem(tokenKey);
  } else {
    inMemoryToken = await SecureStore.getItemAsync(tokenKey);
  }
  return inMemoryToken;
}

async function saveToken(token: string): Promise<void> {
  inMemoryToken = token;
  if (Platform.OS === 'web') {
    if (typeof window !== 'undefined') window.localStorage.setItem(tokenKey, token);
  } else {
    await SecureStore.setItemAsync(tokenKey, token);
  }
}

async function clearToken(): Promise<void> {
  inMemoryToken = null;
  if (Platform.OS === 'web') {
    if (typeof window !== 'undefined') window.localStorage.removeItem(tokenKey);
  } else {
    await SecureStore.deleteItemAsync(tokenKey);
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = await getToken();
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  if (typeof init.body === 'string') headers.set('Content-Type', 'application/json');
  if (token) headers.set('Authorization', `Bearer ${token}`);
  const response = await fetch(`${baseUrl}/api${path}`, { ...init, headers });
  const responseBody = response.status === 204 ? '' : await response.text();
  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    if (responseBody.trim()) {
      try {
        const body = JSON.parse(responseBody) as {
          message?: string;
          error?: string | { message?: string };
        };
        message = typeof body.error === 'string'
          ? body.error
          : body.error?.message ?? body.message ?? message;
      } catch (error) {
        if (!(error instanceof SyntaxError)) throw error;
      }
    }
    throw new Error(message);
  }
  if (response.status === 204) return undefined as T;
  if (!responseBody.trim()) {
    throw new Error(`Server returned an empty response (${response.status}).`);
  }
  try {
    return JSON.parse(responseBody) as T;
  } catch (error) {
    if (!(error instanceof SyntaxError)) throw error;
    throw new Error(`Server returned invalid JSON (${response.status}).`);
  }
}

export const clearAuthToken = clearToken;

export const liveClient: ApiClient = {
  transcribeAudio(audio) {
    return request<{ transcript: string }>('/speech/transcribe', {
      method: 'POST',
      headers: { 'Content-Type': 'audio/wav' },
      body: audio
    });
  },
  searchProfiles(text) {
    return request('/profiles/search', { method: 'POST', body: JSON.stringify({ text }) });
  },
  listProfiles(query) {
    const params = new URLSearchParams();
    if (query?.q) params.set('q', query.q);
    if (query?.location) params.set('location', query.location);
    if (query?.visibility) params.set('visibility', query.visibility);
    const suffix = params.size ? `?${params.toString()}` : '';
    return request<{ items: Profile[]; total: number }>(`/profiles${suffix}`);
  },
  getProfile(id) {
    return request<{ profile: Profile }>(`/profiles/${encodeURIComponent(id)}`).then((result) => result.profile);
  },
  createProfile(input) {
    return request<{ profile: Profile }>('/profiles', { method: 'POST', body: JSON.stringify(input) }).then((result) => result.profile);
  },
  updateProfile(id, input) {
    return request<{ profile: Profile }>(`/profiles/${encodeURIComponent(id)}`, { method: 'PUT', body: JSON.stringify(input) }).then((result) => result.profile);
  },
  deleteProfile(id) {
    return request<void>(`/profiles/${encodeURIComponent(id)}`, { method: 'DELETE' });
  },
  uploadProfileResume(id, file, fileName) {
    const form = new FormData();
    if (Platform.OS === 'web') {
      form.append('resume', file as Blob, fileName);
    } else {
      const nativeFile = file as NativeResumeFile;
      form.append('resume', {
        uri: nativeFile.uri,
        name: fileName,
        type: nativeFile.mimeType ?? 'application/octet-stream'
      } as unknown as Blob);
    }
    return request<{ fileName: string; contentType: string; size: number }>(`/profiles/${encodeURIComponent(id)}/resume`, {
      method: 'POST',
      body: form
    });
  },
  async downloadProfileResume(id) {
    const token = await getToken();
    const headers = new Headers({ Accept: '*/*' });
    if (token) headers.set('Authorization', `Bearer ${token}`);
    const response = await fetch(`${baseUrl}/api/profiles/${encodeURIComponent(id)}/resume`, { headers });
    if (!response.ok) throw new Error(`Failed to download resume (${response.status})`);
    return response.blob();
  },
  deleteProfileResume(id) {
    return request<void>(`/profiles/${encodeURIComponent(id)}/resume`, { method: 'DELETE' });
  },
  listAdminProfiles() {
    return request<{ items: Profile[]; total: number }>('/admin/profiles');
  },
  reviewProfile(id, decision) {
    return request<{ profile: Profile }>(`/admin/profiles/${encodeURIComponent(id)}/review`, {
      method: 'PATCH',
      body: JSON.stringify({ decision })
    }).then((result) => result.profile);
  },
  async login(input) {
    const result = await request<{ token: string; user: AuthUser }>('/auth/login', { method: 'POST', body: JSON.stringify(input) });
    await saveToken(result.token);
    return result;
  },
  async createAccount(input) {
    const result = await request<{ token: string; user: AuthUser }>('/auth/register', { method: 'POST', body: JSON.stringify(input) });
    await saveToken(result.token);
    return result;
  },
  getCurrentUser() {
    return request<{ user: AuthUser }>('/auth/me').then((result) => result.user);
  }
};
