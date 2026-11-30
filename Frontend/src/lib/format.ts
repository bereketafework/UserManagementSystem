import dayjs from "dayjs";
import relativeTime from "dayjs/plugin/relativeTime";

dayjs.extend(relativeTime);

export function formatDate(value: string | null | undefined, fallback = "—"): string {
  return value ? dayjs(value).format("MMM D, YYYY") : fallback;
}

export function formatDateTime(value: string | null | undefined, fallback = "—"): string {
  return value ? dayjs(value).format("MMM D, YYYY · HH:mm") : fallback;
}

export function fromNow(value: string | null | undefined, fallback = "Never"): string {
  return value ? dayjs(value).fromNow() : fallback;
}

export function initials(name: string | null | undefined): string {
  return (
    (name ?? "")
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]!.toUpperCase())
      .join("") || "?"
  );
}

/** Deterministic hue (0-359) from a string, so each person keeps the same avatar colour. */
export function hueFrom(value: string | null | undefined): number {
  let hash = 0;
  for (const char of value ?? "") {
    hash = (hash * 31 + char.charCodeAt(0)) | 0;
  }
  return Math.abs(hash) % 360;
}

export function greeting(date = new Date()): string {
  const hour = date.getHours();
  if (hour < 12) return "Good morning";
  if (hour < 18) return "Good afternoon";
  return "Good evening";
}
