// Typed wrappers around every backend endpoint the app uses - and nothing else.
// The company is identified by its name at sign-in; afterwards the access token
// carries the tenant, so no request ever includes a tenant id.

import type {
  ChangePasswordRequest,
  CompanyBranding,
  CompanyBrandingSettings,
  ChangePasswordResponse,
  CreateUserRequest,
  ListUsersParams,
  LoginRequest,
  LoginResponse,
  PaginatedResponse,
  RegisterCompanyRequest,
  RegisterCompanyResponse,
  UpdateUserRequest,
  UserDto,
} from "@/types/api";
import { compact } from "@/lib/utils";

import { API, http } from "./http";

const USERS = `${API.tenantProtected}/users`;
const AUTH = `${API.tenantPublic}/auth`;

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

export const usersApi = {
  list: (params: ListUsersParams) =>
    http
      .get<PaginatedResponse<UserDto>>(USERS, { params: compact({ ...params }) })
      .then((r) => r.data),

  /** Total matching a filter, without transferring the rows. */
  count: (filters: Omit<ListUsersParams, "pageNumber" | "pageSize"> = {}) =>
    usersApi.list({ pageNumber: 1, pageSize: 1, ...filters }).then((page) => page.totalCount),

  me: () => http.get<UserDto>(`${USERS}/me`).then((r) => r.data),

  get: (id: string) => http.get<UserDto>(`${USERS}/${encodeURIComponent(id)}`).then((r) => r.data),

  create: (body: CreateUserRequest) => http.post<UserDto>(USERS, body).then((r) => r.data),

  update: (id: string, body: UpdateUserRequest) =>
    http.patch<UserDto>(`${USERS}/${encodeURIComponent(id)}`, body).then((r) => r.data),

  remove: (id: string) =>
    http.delete<void>(`${USERS}/${encodeURIComponent(id)}`).then(() => undefined),

  resendInvite: (id: string) =>
    http.post<UserDto>(`${USERS}/${encodeURIComponent(id)}/resend-otp`, {}).then((r) => r.data),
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
