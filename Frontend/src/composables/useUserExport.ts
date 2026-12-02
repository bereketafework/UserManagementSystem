import { ref } from "vue";
import { toast } from "vue-sonner";

import { getErrorMessage } from "@/lib/api/errors";
import { usersApi } from "@/lib/api/services";
import type { ListUsersParams, UserDto } from "@/types/api";

const PAGE = 100; // backend maximum page size
const MAX_ROWS = 10_000;

function csvCell(value: string): string {
  // Quote everything; neutralise spreadsheet formula injection.
  const safe = /^[=+\-@\t\r]/.test(value) ? `'${value}` : value;
  return `"${safe.replace(/"/g, '""')}"`;
}

/** Exports every user matching the current filters as CSV (no internal IDs). */
export function useUserExport() {
  const exporting = ref(false);

  async function exportCsv(
    filters: Omit<ListUsersParams, "pageNumber" | "pageSize">,
    fileLabel: string,
  ): Promise<void> {
    exporting.value = true;
    try {
      const rows: UserDto[] = [];
      for (let page = 1; rows.length < MAX_ROWS; page++) {
        const result = await usersApi.list({ ...filters, pageNumber: page, pageSize: PAGE });
        rows.push(...result.items);
        if (page >= result.totalPages || result.items.length === 0) break;
      }

      const header = [
        "Full name",
        "Email",
        "Roles",
        "Status",
        "Invite pending",
        "Last sign-in",
        "Added",
      ];
      const lines = rows.map((u) =>
        [
          u.fullName,
          u.email,
          u.roles.map((r) => r.name).join(", "),
          u.isActive ? "Active" : "Inactive",
          u.mustChangePassword ? "Yes" : "No",
          u.lastLoginAt ?? "",
          u.createdAt,
        ]
          .map(csvCell)
          .join(","),
      );
      const blob = new Blob(["﻿" + [header.map(csvCell).join(","), ...lines].join("\r\n")], {
        type: "text/csv;charset=utf-8",
      });
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = `${fileLabel.replace(/[^\w-]+/g, "-").toLowerCase()}-users-${new Date().toISOString().slice(0, 10)}.csv`;
      link.click();
      URL.revokeObjectURL(url);
      toast.success("Export ready", {
        description: `${rows.length.toLocaleString()} users exported.`,
      });
    } catch (error) {
      toast.error("Export failed", { description: getErrorMessage(error) });
    } finally {
      exporting.value = false;
    }
  }

  return { exporting, exportCsv };
}
