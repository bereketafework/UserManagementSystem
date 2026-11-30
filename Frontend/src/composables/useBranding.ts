// TanStack Query hooks for company branding. Every successful change is applied to
// the whole app immediately (and cached for the next visit) by the branding store.

import { useMutation, useQuery, useQueryClient } from "@tanstack/vue-query";

import { brandingApi } from "@/lib/api/services";
import { useBrandingStore } from "@/stores/branding";
import type { CompanyBranding, CompanyBrandingSettings } from "@/types/api";

export const brandingKey = ["company", "branding"] as const;

export function useCompanyBrandingQuery() {
  return useQuery({
    queryKey: brandingKey,
    queryFn: brandingApi.get,
    staleTime: 5 * 60_000,
  });
}

function useApplyBranding() {
  const queryClient = useQueryClient();
  const store = useBrandingStore();
  return (branding: CompanyBranding) => {
    queryClient.setQueryData(brandingKey, branding);
    store.apply(branding);
  };
}

export function useUpdateBranding() {
  const applyBranding = useApplyBranding();
  return useMutation({
    mutationFn: (settings: CompanyBrandingSettings) => brandingApi.update(settings),
    onSuccess: applyBranding,
  });
}

export function useUploadLogo() {
  const applyBranding = useApplyBranding();
  return useMutation({
    mutationFn: ({ file, fileName }: { file: Blob; fileName: string }) =>
      brandingApi.uploadLogo(file, fileName),
    onSuccess: applyBranding,
  });
}

export function useRemoveLogo() {
  const applyBranding = useApplyBranding();
  return useMutation({ mutationFn: brandingApi.removeLogo, onSuccess: applyBranding });
}

export function useResetBranding() {
  const applyBranding = useApplyBranding();
  return useMutation({ mutationFn: brandingApi.reset, onSuccess: applyBranding });
}
