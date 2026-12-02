// Shapes of the backend contracts (camelCase JSON, enums serialized as strings).
// See Backend/docs/multi-tenant-access.md. No contract carries a tenant id: a person
// picks a workspace by company name and every protected call is scoped by the tenant
// inside the access token.

/** A role as embedded in users and sign-in responses. */
export interface RoleRef {
  id: string;
  name: string;
}

export interface UserDto {
  id: string;
  email: string;
  fullName: string;
  roles: RoleRef[];
  isActive: boolean;
  /** From the global account (shared by every workspace the person belongs to). */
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
  roleId?: string | null;
  isActive?: boolean | null;
}

export interface CreateUserRequest {
  email: string;
  fullName: string;
  /** Omitted: the server assigns the Member role. */
  roleIds?: string[];
}

export interface UpdateUserRequest {
  fullName?: string;
  isActive?: boolean;
  roleIds?: string[];
}

// Sign-in and workspaces -----------------------------------------------------------

export interface LoginRequest {
  email: string;
  password: string;
  /** Optional: sign straight in to this workspace. */
  companyName?: string;
}

export interface WorkspaceDto {
  companyName: string;
}

/** Returned by sign-in and by workspace selection / switching. */
export interface LoginResponse {
  /** An access, workspace-selection or password-reset token (see token_use). */
  accessToken: string;
  expiresAt: string;
  requiresPasswordChange: boolean;
  requiresWorkspaceSelection: boolean;
  userId: string;
  /** Null unless accessToken is an access token. */
  companyName: string | null;
  email: string;
  fullName: string;
  workspaces: WorkspaceDto[] | null;
  roles: RoleRef[] | null;
  products: string[] | null;
  permissions: string[] | null;
  message: string;
}

export interface SelectWorkspaceRequest {
  companyName: string;
}

export interface ChangePasswordRequest {
  email: string;
  /** The one-time password while the account still has to choose a password. */
  currentPassword: string;
  newPassword: string;
}

export interface ChangePasswordResponse {
  email: string;
  message: string;
}

// Products and access ----------------------------------------------------------------

/** GET central/public/api/v1/products */
export interface ProductDto {
  code: string;
  name: string;
  description: string;
}

export interface ProductAccessDto extends ProductDto {
  /** The company has an active subscription. */
  subscribed: boolean;
  /** The signed-in person has at least one permission of this product. */
  accessible: boolean;
  expiresAt: string | null;
}

/** GET .../access/me: live roles, effective permissions and products. */
export interface AccessMeDto {
  userId: string;
  companyName: string;
  roles: RoleRef[];
  permissions: string[];
  products: ProductAccessDto[];
}

export interface PermissionDto {
  code: string;
  name: string;
  description: string;
}

/** GET .../access/permissions: the permission catalog grouped by product. */
export interface PermissionGroupDto {
  productCode: string;
  productName: string;
  subscribed: boolean;
  permissions: PermissionDto[];
}

// Roles ------------------------------------------------------------------------------

export interface RoleDto {
  id: string;
  name: string;
  description: string | null;
  /** Seeded system roles (Administrator, Member) cannot be edited or deleted. */
  isSystem: boolean;
  /** Every permission of every subscribed product (Administrator). */
  grantsAllPermissions: boolean;
  permissions: string[];
  userCount: number;
}

export interface SaveRoleRequest {
  name: string;
  description?: string | null;
  permissions: string[];
}

// Company registration ---------------------------------------------------------------

export interface RegisterCompanyRequest {
  companyName: string;
  companyEmail: string;
  adminFullName: string | null;
  defaultLocale: string | null;
  /** Product codes from GET central/public/api/v1/products. */
  products?: string[];
}

/** Identical whether or not the email already had an account (no account discovery). */
export interface RegisterCompanyResponse {
  companyName: string;
  adminEmail: string;
  products: string[];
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
