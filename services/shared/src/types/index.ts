export type ProfileVisibility = 'Visible' | 'Limited' | 'Private';
export type ReviewStatus = 'Approved' | 'Pending' | 'Rejected' | 'Blacklisted';

export interface Profile {
  id: string;
  ownerId: string;
  name: string;
  location: string;
  interests: string[];
  visibility: ProfileVisibility;
  reviewStatus: ReviewStatus;
  submittedAt?: string;
}

export interface AuthUser { id: string; name: string; email: string; isAdmin: boolean }
