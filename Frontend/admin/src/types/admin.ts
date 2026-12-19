export interface ApiResponse<T> {
  isSuccess: boolean;
  message?: string;
  data: T;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface UserListItem {
  id: string;
  username: string;
  fullName: string | null;
  email: string;
  phone: string | null;
  avatarUrl: string | null;
  status: boolean;
  trustScore: number;
  createdAt: string;
  roles: string[];
}

export interface RoleDto {
  id: string;
  roleName: string;
  description: string | null;
}

export interface UsersTableMeta {
  onToggleStatus: (userId: string) => void;
  onEditRoles: (user: UserListItem) => void;
}
