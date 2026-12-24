export interface Profile {
  id: string;
  ownerId: string;
  name: string;
  location: string;
  interests: string[];
  visibility: 'Visible' | 'Limited' | 'Private';
  reviewStatus: 'Approved' | 'Pending' | 'Rejected' | 'Blacklisted';
  submittedAt?: string;
  resumeFileName?: string;
  resumeContentType?: string;
  resumeSize?: number;
  avatarUrl: string;
}

export interface AuthUser { id: string; name: string; email: string; isAdmin: boolean; avatarUrl: string }
export interface ProfileInput { name: string; location: string; interests: string[]; visibility: Profile['visibility'] }
export interface ProfileSearchFilter { query: string | null; location: string | null; interests: string[] }
export interface ProfileSearchResult { filter: ProfileSearchFilter; items: Profile[]; total: number }
export interface LoginInput { email: string; password: string }
export interface CreateAccountInput { name: string; email: string; password: string }
export interface NativeResumeFile { uri: string; name: string; mimeType?: string; size?: number }

export interface ApiClient {
  listProfiles(query?: { q?: string; location?: string; visibility?: string }): Promise<{ items: Profile[]; total: number }>;
  transcribeAudio(audio: Blob): Promise<{ transcript: string }>;
  searchProfiles(text: string): Promise<ProfileSearchResult>;
  getProfile(id: string): Promise<Profile>;
  createProfile(input: ProfileInput): Promise<Profile>;
  updateProfile(id: string, input: ProfileInput): Promise<Profile>;
  deleteProfile(id: string): Promise<void>;
  uploadProfileResume(id: string, file: Blob | NativeResumeFile, fileName: string): Promise<{ fileName: string; contentType: string; size: number }>;
  downloadProfileResume(id: string): Promise<Blob>;
  deleteProfileResume(id: string): Promise<void>;
  listAdminProfiles(): Promise<{ items: Profile[]; total: number }>;
  reviewProfile(id: string, decision: 'approve' | 'reject' | 'blacklist'): Promise<Profile>;
  login(input: LoginInput): Promise<{ token: string; user: AuthUser }>;
  createAccount(input: CreateAccountInput): Promise<{ token: string; user: AuthUser }>;
  getCurrentUser(): Promise<AuthUser>;
}
