export interface CreateProfileInput {
  name: string;
  location: string;
  interests: string[];
  visibility: 'Visible' | 'Limited' | 'Private';
}

export interface RegisterInput { name: string; email: string; password: string }
export interface LoginInput { email: string; password: string }
