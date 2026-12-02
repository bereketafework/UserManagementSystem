// Typed wrappers around every backend endpoint the app uses - and nothing else.
// A workspace is identified by its company name; afterwards the access token
// carries the tenant, so no request ever includes a tenant id.

import type {
  AccessMeDto,
  ChangePasswordRequest,
  ChangePasswordResponse,
  CompanyBranding,
  CompanyBrandingSettings,
  CreateUserRequest,
  ListUsersParams,
  LoginRequest,
  LoginResponse,
  PaginatedResponse,
  PermissionGroupDto,
  ProductDto,
  RegisterCompanyRequest,
  RegisterCompanyResponse,
  RoleDto,
  SaveRoleRequest,
  SelectWorkspaceRequest,
  UpdateUserRequest,
  UserDto,
  WorkspaceDto,
} from "@/types/api";
import { compact } from "@/lib/utils";

import { API, http } from "./http";

const USERS = `${API.tenantProtected}/users`;
const ROLES = `${API.tenantProtected}/roles`;
const ACCESS = `${API.tenantProtected}/access`;
const ACCOUNT = `${API.tenantProtected}/account`;
const AUTH = `${API.tenantPublic}/auth`;

const id = (value: string) => encodeURIComponent(value);

/** Sends an explicit bearer token instead of the signed-in session's one. */
const withToken = (token?: string) =>
  token ? { headers: { Authorization: `Bearer ${token}` } } : undefined;

export const productsApi = {
  /** Public catalog of products a company can subscribe to. */
  list: () => http.get<ProductDto[]>(`${API.centralPublic}/products`).then((r) => r.data),
};

export const companyApi = {
  /** Provisions the company database synchronously, so allow it plenty of time. */
  register: (body: RegisterCompanyRequest) =>
    http
      .post<RegisterCompanyResponse>(`${API.centralPublic}/tenants/register`, body, {
        timeout: 120_000,
      })
      .then((r) => r.data),
};

export const authApi = {
  login: (body: LoginRequest) =>
    http.post<LoginResponse>(`${AUTH}/login`, body).then((r) => r.data),

  changePassword: (body: ChangePasswordRequest) =>
    http.post<ChangePasswordResponse>(`${AUTH}/change-password`, body).then((r) => r.data),
};

/** Accepts an access token, or the workspace-selection token while signing in. */
export const accountApi = {
  workspaces: (token?: string) =>
    http.get<WorkspaceDto[]>(`${ACCOUNT}/workspaces`, withToken(token)).then((r) => r.data),

  /** Signs in to (or switches to) a workspace: returns an access token for it. */
  selectWorkspace: (body: SelectWorkspaceRequest, token?: string) =>
    http
      .post<LoginResponse>(`${ACCOUNT}/workspaces/select`, body, withToken(token))
      .then((r) => r.data),
};

export const accessApi = {
  me: () => http.get<AccessMeDto>(`${ACCESS}/me`).then((r) => r.data),

  permissions: () => http.get<PermissionGroupDto[]>(`${ACCESS}/permissions`).then((r) => r.data),
};

export const rolesApi = {
  list: () => http.get<RoleDto[]>(ROLES).then((r) => r.data),

  get: (roleId: string) => http.get<RoleDto>(`${ROLES}/${id(roleId)}`).then((r) => r.data),

  create: (body: SaveRoleRequest) => http.post<RoleDto>(ROLES, body).then((r) => r.data),

  update: (roleId: string, body: SaveRoleRequest) =>
    http.put<RoleDto>(`${ROLES}/${id(roleId)}`, body).then((r) => r.data),

  remove: (roleId: string) => http.delete<void>(`${ROLES}/${id(roleId)}`).then(() => undefined),
};

export const usersApi = {
  list: (params: ListUsersParams) =>
    http
      .get<PaginatedResponse<UserDto>>(USERS, { params: compact({ ...params }) })
      .then((r) => r.data),

  /** Total matching a filter, without transferring the rows. */
  count: (filters: Omit<ListUsersParams, "pageNumber" | "pageSize"> = {}) =>
    usersApi.list({ pageNumber: 1, pageSize: 1, ...filters }).then((page) => page.totalCount),

  me: () => http.get<UserDto>(`${USERS}/me`).then((r) => r.data),

  get: (userId: string) => http.get<UserDto>(`${USERS}/${id(userId)}`).then((r) => r.data),

  create: (body: CreateUserRequest) => http.post<UserDto>(USERS, body).then((r) => r.data),

  update: (userId: string, body: UpdateUserRequest) =>
    http.patch<UserDto>(`${USERS}/${id(userId)}`, body).then((r) => r.data),

  /** Removes the person from this company only; their account stays. */
  remove: (userId: string) => http.delete<void>(`${USERS}/${id(userId)}`).then(() => undefined),

  /** 400 once the person has chosen a password. */
  resendInvite: (userId: string) =>
    http.post<UserDto>(`${USERS}/${id(userId)}/resend-otp`, {}).then((r) => r.data),
};

const BRANDING = `${API.tenantProtected}/company/branding`;

export const brandingApi = {
  get: () => http.get<CompanyBranding>(BRANDING).then((r) => r.data),

  update: (settings: CompanyBrandingSettings) =>
    http.put<CompanyBranding>(BRANDING, settings).then((r) => r.data),

  uploadLogo: (file: Blob, fileName: string) => {
    const form = new FormData();
    form.append("file", file, fileName);
    // Let the browser set the multipart boundary.
    return http
      .put<CompanyBranding>(`${BRANDING}/logo`, form, { headers: { "Content-Type": undefined } })
      .then((r) => r.data);
  },

  removeLogo: () => http.delete<CompanyBranding>(`${BRANDING}/logo`).then((r) => r.data),

  reset: () => http.delete<CompanyBranding>(BRANDING).then((r) => r.data),
};
