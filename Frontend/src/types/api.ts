// Shapes of the backend contracts (camelCase JSON, enums serialized as strings).
// No contract carries a tenant id: sign-in uses the company name and every
// protected call is scoped by the tenant inside the access token.

export type UserRole = "Admin" | "Member";

export interface UserDto {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  mustChangePassword: boolean;
  lastLoginAt: string | null;
  passwordChangedAt: string | null;
  createdAt: string;
  updatedAt: string | null;
}

/** PaginatedResponseDto<T>: `from` / `to` are 1-based row numbers. */
export interface PaginatedResponse<T> {
  currentPage: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  from: number;
  to: number;
  items: T[];
}

export interface ListUsersParams {
  pageNumber: number;
  pageSize: number;
  search?: string | null;
  role?: UserRole | null;
  isActive?: boolean | null;
}

export interface CreateUserRequest {
  email: string;
  fullName: string;
  role: UserRole;
}

export interface UpdateUserRequest {
  fullName?: string;
  role?: UserRole;
  isActive?: boolean;
}

export interface LoginRequest {
  companyName: string;
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  requiresPasswordChange: boolean;
  userId: string;
  companyName: string;
  email: string;
  fullName: string;
  role: UserRole;
  message: string;
}

export interface ChangePasswordRequest {
  companyName: string;
  email: string;
  currentPassword: string;
  newPassword: string;
}

export interface ChangePasswordResponse {
  email: string;
  message: string;
}

export interface RegisterCompanyRequest {
  companyName: string;
  companyEmail: string;
  adminFullName: string | null;
  defaultLocale: string | null;
}

export interface RegisterCompanyResponse {
  companyName: string;
  adminEmail: string;
  message: string;
}

/** RFC 7807 ProblemDetails as produced by the backend's GlobalExceptionHandler. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errorCode?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

// Company branding ----------------------------------------------------------------

export type SidebarStyle = "Default" | "Tinted" | "Brand";
export type CornerRadius = "Sharp" | "Small" | "Medium" | "Large";
export type BrandFontFamily = "Inter" | "System" | "Serif" | "Rounded";
export type UiDensity = "Comfortable" | "Compact";
export type CompanyThemeMode = "System" | "Light" | "Dark";

export interface CompanyLogo {
  dataUrl: string;
  contentType: string;
  sizeBytes: number;
}

/** Settings an admin can change (PUT .../company/branding, full replace). */
export interface CompanyBrandingSettings {
  displayName: string | null;
  tagline: string | null;
  welcomeMessage: string | null;
  primaryColor: string;
  sidebarStyle: SidebarStyle;
  cornerRadius: CornerRadius;
  fontFamily: BrandFontFamily;
  density: UiDensity;
  defaultThemeMode: CompanyThemeMode;
  supportEmail: string | null;
  supportUrl: string | null;
}

/** GET .../company/branding — defaults when the company never customized anything. */
export interface CompanyBranding extends CompanyBrandingSettings {
  companyName: string;
  logo: CompanyLogo | null;
  isCustomized: boolean;
  updatedAt: string | null;
}
