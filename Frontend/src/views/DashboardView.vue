<script setup lang="ts">
import {
  ArrowRight,
  Ban,
  Copy,
  Lock,
  LogIn,
  MailCheck,
  Palette,
  RefreshCw,
  ShieldCheck,
  Sparkles,
  UserCheck,
  UserPlus,
  Users,
  UserX,
} from "@lucide/vue";
import { computed, ref } from "vue";

import CompanyMark from "@/components/shared/CompanyMark.vue";
import EmptyState from "@/components/shared/EmptyState.vue";
import SplitBar from "@/components/shared/SplitBar.vue";
import StatCard from "@/components/shared/StatCard.vue";
import {
  Avatar,
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  Skeleton,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from "@/components/ui";
import { useAccessQuery } from "@/composables/useAccess";
import { useSessionActions } from "@/composables/useSessionActions";
import { useUsersQuery, useUserStatsQuery } from "@/composables/useUsers";
import { getErrorMessage } from "@/lib/api/errors";
import { formatDate, fromNow, greeting } from "@/lib/format";
import { PERMISSIONS, PLATFORM_PRODUCT, productIcon } from "@/lib/permissions";
import { cn } from "@/lib/utils";
import { useBrandingStore } from "@/stores/branding";
import { useSessionStore } from "@/stores/session";
import { useUiStore } from "@/stores/ui";
import { useUserActionsStore } from "@/stores/userActions";
import type { ProductAccessDto, UserDto } from "@/types/api";

const SAMPLE_SIZE = 100; // backend maximum page size

const session = useSessionStore();
const branding = useBrandingStore();
const ui = useUiStore();

const companyLabel = computed(() => branding.brandName ?? session.workspace?.companyName);
const showWelcome = computed(
  () => !!(branding.active?.welcomeMessage?.trim() || branding.active?.tagline?.trim()),
);
const actions = useUserActionsStore();
const { signInLink, copySignInLink } = useSessionActions();

const canReadUsers = computed(() => session.can(PERMISSIONS.usersRead));
const canManageUsers = computed(() => session.can(PERMISSIONS.usersManage));
const canBrand = computed(() => session.can(PERMISSIONS.brandingManage));

const { data: stats, isPending: statsPending } = useUserStatsQuery();
const { data: sample, isPending: samplePending } = useUsersQuery(
  { pageNumber: 1, pageSize: SAMPLE_SIZE },
  canReadUsers,
);

// Products (ERP / LMS / EMR): accessible, subscribed without access, or not subscribed.
const {
  data: access,
  isPending: accessPending,
  isError: accessError,
  error: accessErrorDetail,
  refetch: refetchAccess,
} = useAccessQuery();

function productState(product: ProductAccessDto) {
  if (product.accessible) {
    return {
      label: "Access",
      variant: "success" as const,
      icon: null,
      hint: product.expiresAt
        ? `Subscribed until ${formatDate(product.expiresAt)}.`
        : "Included in your role.",
    };
  }
  if (product.subscribed) {
    return {
      label: "No access",
      variant: "warning" as const,
      icon: Lock,
      hint: "Your company uses it, but your role doesn't include it. Ask an administrator.",
    };
  }
  return {
    label: "Not subscribed",
    variant: "outline" as const,
    icon: Ban,
    hint: `${companyLabel.value} hasn't subscribed to ${product.name}.`,
  };
}

const productCards = computed(() =>
  (access.value?.products ?? [])
    .filter((p) => p.code.toLowerCase() !== PLATFORM_PRODUCT)
    .map((product) => ({ product, state: productState(product) })),
);

const firstName = computed(() => session.profile?.fullName.split(" ")[0] ?? "there");
const pct = (part?: number, whole?: number) =>
  part != null && whole ? `${Math.round((part / whole) * 100)}% of everyone` : undefined;

// The API lists users alphabetically, so activity views are derived from one page.
const people = computed<UserDto[]>(() => sample.value?.items ?? []);
const truncated = computed(() => (sample.value?.totalCount ?? 0) > people.value.length);
const recentlyActive = computed(() =>
  people.value
    .filter((u) => u.lastLoginAt)
    .sort((a, b) => b.lastLoginAt!.localeCompare(a.lastLoginAt!))
    .slice(0, 6),
);
const newest = computed(() =>
  [...people.value].sort((a, b) => b.createdAt.localeCompare(a.createdAt)).slice(0, 6),
);
const pendingInvites = computed(() => people.value.filter((u) => u.mustChangePassword));

const activityTab = ref<"active" | "newest" | "pending">("active");
const lists = computed(() => ({
  active: {
    items: recentlyActive.value,
    empty: "Nobody has signed in yet.",
    time: (u: UserDto) => `Signed in ${fromNow(u.lastLoginAt)}`,
  },
  newest: {
    items: newest.value,
    empty: "No teammates yet.",
    time: (u: UserDto) => `Added ${fromNow(u.createdAt)}`,
  },
  pending: {
    items: pendingInvites.value.slice(0, 6),
    empty: "Everyone has finished setting up their account.",
    time: (u: UserDto) => `Invited ${fromNow(u.createdAt)}`,
  },
}));

const isSolo = computed(() => canManageUsers.value && stats.value?.total === 1);
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <!-- Greeting -->
    <div class="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 class="text-2xl font-semibold tracking-tight">{{ greeting() }}, {{ firstName }}</h1>
        <p class="mt-1 text-sm text-muted-foreground">
          {{
            canReadUsers
              ? `Here's who has access to ${companyLabel} today.`
              : `Here's what you can use in ${companyLabel}.`
          }}
        </p>
      </div>
      <div class="flex flex-wrap gap-2">
        <Button v-if="canReadUsers" variant="outline" as-child>
          <RouterLink :to="{ name: 'users' }"><Users /> View users</RouterLink>
        </Button>
        <Button v-if="canManageUsers" @click="actions.invite()"><UserPlus /> Invite user</Button>
      </div>
    </div>

    <!-- Company welcome (set by an admin on the Branding page) -->
    <Card
      v-if="showWelcome"
      class="relative overflow-hidden border-primary/20 bg-gradient-to-br from-primary/10 via-card to-card"
    >
      <div
        class="pointer-events-none absolute -top-16 -right-16 size-56 rounded-full bg-primary/10 blur-3xl"
        aria-hidden="true"
      />
      <CardContent class="relative flex flex-col gap-4 sm:flex-row sm:items-start">
        <CompanyMark :name="companyLabel" :logo-url="branding.logoUrl" size="lg" />
        <div class="grid min-w-0 flex-1 gap-1">
          <p class="font-semibold">{{ companyLabel }}</p>
          <p v-if="branding.active?.tagline" class="text-sm text-muted-foreground">
            {{ branding.active.tagline }}
          </p>
          <p
            v-if="branding.active?.welcomeMessage"
            class="mt-1 text-sm leading-relaxed whitespace-pre-line"
          >
            {{ branding.active.welcomeMessage }}
          </p>
        </div>
        <Button v-if="canBrand" variant="ghost" size="sm" as-child>
          <RouterLink :to="{ name: 'company' }"><Palette /> Customize</RouterLink>
        </Button>
      </CardContent>
    </Card>

    <!-- Onboarding -->
    <Card
      v-if="isSolo"
      class="relative overflow-hidden border-primary/30 bg-gradient-to-br from-primary/10 via-card to-card"
    >
      <CardContent class="flex flex-col gap-4 sm:flex-row sm:items-center">
        <span
          class="flex size-11 shrink-0 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-lg shadow-primary/30"
        >
          <Sparkles class="size-5" />
        </span>
        <div class="grid flex-1 gap-1">
          <p class="font-semibold">Your workspace is set up. Invite your team next.</p>
          <p class="text-sm text-muted-foreground">
            Each teammate gets an email with everything they need to sign in.
          </p>
        </div>
        <Button @click="actions.invite()"><UserPlus /> Invite your first teammate</Button>
      </CardContent>
    </Card>

    <!-- Products -->
    <Card>
      <CardHeader>
        <CardTitle>Products</CardTitle>
        <CardDescription>The products you can open in {{ companyLabel }}.</CardDescription>
      </CardHeader>
      <CardContent class="pt-4">
        <div v-if="accessPending" class="grid gap-3 md:grid-cols-3">
          <Skeleton v-for="i in 3" :key="i" class="h-36 rounded-lg" />
        </div>
        <div
          v-else-if="accessError"
          class="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-dashed p-4 text-sm text-muted-foreground"
        >
          {{ getErrorMessage(accessErrorDetail, "Couldn't load your products.") }}
          <Button variant="outline" size="sm" @click="refetchAccess()"
            ><RefreshCw /> Try again</Button
          >
        </div>
        <p v-else-if="!productCards.length" class="text-sm text-muted-foreground">
          No products are available yet.
        </p>
        <ul v-else class="grid gap-3 md:grid-cols-3">
          <li
            v-for="{ product, state } in productCards"
            :key="product.code"
            :class="
              cn('flex flex-col gap-3 rounded-lg border p-4', !product.accessible && 'bg-muted/40')
            "
          >
            <div class="flex items-center justify-between gap-2">
              <span
                :class="
                  cn(
                    'flex size-9 items-center justify-center rounded-lg',
                    product.accessible
                      ? 'bg-primary/10 text-primary'
                      : 'bg-muted text-muted-foreground',
                  )
                "
              >
                <component :is="productIcon(product.code)" class="size-4" />
              </span>
              <Badge :variant="state.variant" :dot="product.accessible">
                <component :is="state.icon" v-if="state.icon" />
                {{ state.label }}
              </Badge>
            </div>
            <div class="grid gap-1">
              <p :class="cn('font-semibold', !product.accessible && 'text-muted-foreground')">
                {{ product.name }}
              </p>
              <p class="line-clamp-2 text-sm text-muted-foreground">{{ product.description }}</p>
            </div>
            <p class="mt-auto text-xs text-muted-foreground">{{ state.hint }}</p>
          </li>
        </ul>
      </CardContent>
    </Card>

    <!-- KPIs -->
    <div v-if="canReadUsers" class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      <StatCard
        label="Total users"
        :value="stats?.total"
        :icon="Users"
        caption="Everyone in the workspace"
        :loading="statsPending"
      />
      <StatCard
        label="Active"
        :value="stats?.active"
        :icon="UserCheck"
        :caption="pct(stats?.active, stats?.total)"
        :loading="statsPending"
      />
      <StatCard
        label="Inactive"
        :value="stats?.inactive"
        :icon="UserX"
        :caption="stats?.inactive ? 'Blocked from signing in' : 'No one is blocked'"
        :loading="statsPending"
      />
      <StatCard
        label="Administrators"
        :value="stats?.administrators"
        :icon="ShieldCheck"
        :caption="pct(stats?.administrators, stats?.total)"
        :loading="statsPending"
      />
    </div>

    <div :class="cn('grid gap-6', canReadUsers && 'lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]')">
      <!-- Activity -->
      <Card v-if="canReadUsers" class="min-w-0">
        <CardHeader>
          <CardTitle>Activity</CardTitle>
          <CardDescription>
            Recent sign-ins, new teammates and pending invitations.
          </CardDescription>
          <template #action>
            <Button variant="ghost" size="sm" as-child>
              <RouterLink :to="{ name: 'users' }">All users <ArrowRight /></RouterLink>
            </Button>
          </template>
        </CardHeader>
        <CardContent class="pt-3">
          <Tabs v-model="activityTab">
            <TabsList class="mb-2">
              <TabsTrigger value="active"><LogIn /> Recently active</TabsTrigger>
              <TabsTrigger value="newest"><Sparkles /> Newest</TabsTrigger>
              <TabsTrigger value="pending">
                <MailCheck /> Pending
                <Badge v-if="pendingInvites.length" variant="warning" class="px-1.5 py-0">{{
                  pendingInvites.length
                }}</Badge>
              </TabsTrigger>
            </TabsList>

            <TabsContent v-for="(list, key) in lists" :key="key" :value="key" class="outline-none">
              <ul v-if="samplePending" class="grid gap-1">
                <li v-for="i in 5" :key="i" class="flex items-center gap-3 px-2 py-2.5">
                  <Skeleton class="size-9 rounded-full" />
                  <div class="grid flex-1 gap-1.5">
                    <Skeleton class="h-3.5 w-36" />
                    <Skeleton class="h-3 w-48" />
                  </div>
                </li>
              </ul>
              <EmptyState
                v-else-if="!list.items.length"
                :icon="Users"
                :title="list.empty"
                class="py-10"
              />
              <ul v-else class="grid gap-0.5">
                <li v-for="user in list.items" :key="user.id">
                  <button
                    type="button"
                    class="flex w-full cursor-pointer items-center gap-3 rounded-lg px-2 py-2.5 text-left transition-colors outline-none hover:bg-muted/60 focus-visible:ring-[3px] focus-visible:ring-ring/30"
                    @click="ui.openUser(user.id)"
                  >
                    <Avatar :name="user.fullName" :seed="user.email" />
                    <span class="grid min-w-0 flex-1 leading-tight">
                      <span class="truncate text-sm font-medium">{{ user.fullName }}</span>
                      <span class="truncate text-[13px] text-muted-foreground">{{
                        user.email
                      }}</span>
                    </span>
                    <span class="hidden text-xs text-muted-foreground sm:block">{{
                      list.time(user)
                    }}</span>
                  </button>
                </li>
              </ul>
            </TabsContent>
          </Tabs>
          <p v-if="truncated" class="mt-3 text-xs text-muted-foreground">
            Based on the first {{ people.length }} people alphabetically.
          </p>
        </CardContent>
      </Card>

      <div class="grid min-w-0 grid-cols-1 content-start gap-6">
        <!-- Composition -->
        <Card v-if="canReadUsers">
          <CardHeader>
            <CardTitle>Team composition</CardTitle>
            <CardDescription>How access is split across your team.</CardDescription>
          </CardHeader>
          <CardContent class="grid grid-cols-1 gap-6 pt-4">
            <template v-if="statsPending">
              <div v-for="i in 2" :key="i" class="grid gap-3">
                <Skeleton class="h-2 w-full rounded-full" />
                <Skeleton class="h-4 w-full" />
                <Skeleton class="h-4 w-full" />
              </div>
            </template>
            <template v-else-if="stats && stats.total">
              <div class="grid gap-2.5">
                <p class="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  Status
                </p>
                <SplitBar
                  label="Status"
                  :parts="[
                    { key: 'active', label: 'Active', value: stats.active, swatch: 'bg-primary' },
                    {
                      key: 'inactive',
                      label: 'Inactive',
                      value: stats.inactive,
                      swatch: 'bg-muted-foreground/35',
                    },
                  ]"
                />
              </div>
              <div class="grid gap-2.5">
                <p class="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  Role
                </p>
                <SplitBar
                  label="Role"
                  :parts="[
                    {
                      key: 'administrators',
                      label: 'Administrators',
                      value: stats.administrators,
                      swatch: 'bg-primary',
                    },
                    {
                      key: 'others',
                      label: 'Other roles',
                      value: stats.others,
                      swatch: 'bg-muted-foreground/35',
                    },
                  ]"
                />
              </div>
            </template>
            <p v-else class="text-sm text-muted-foreground">No users yet.</p>
          </CardContent>
        </Card>

        <!-- Share -->
        <Card>
          <CardHeader>
            <CardTitle>Sign-in link</CardTitle>
            <CardDescription
              >Opens the sign-in page with {{ companyLabel }} already selected.</CardDescription
            >
          </CardHeader>
          <CardContent class="grid grid-cols-1 gap-3 pt-4">
            <div class="flex items-center gap-2 rounded-lg border bg-muted/40 py-1.5 pr-1.5 pl-3">
              <span class="min-w-0 flex-1 truncate font-mono text-xs text-muted-foreground">{{
                signInLink
              }}</span>
              <Button size="sm" variant="outline" @click="copySignInLink"><Copy /> Copy</Button>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  </div>
</template>
