import { useClipboard } from "@vueuse/core";
import { computed } from "vue";
import { useRouter } from "vue-router";
import { toast } from "vue-sonner";

import { useSessionStore } from "@/stores/session";

/** Sign-out and the shareable workspace sign-in link (company name, never the tenant ID). */
export function useSessionActions() {
  const session = useSessionStore();
  const router = useRouter();
  const { copy } = useClipboard({ legacy: true });

  const signInLink = computed(() => {
    const company = session.workspace?.companyName;
    if (!company) return "";
    const { href } = router.resolve({ name: "login", query: { company } });
    return new URL(href, window.location.origin).toString();
  });

  async function copySignInLink(): Promise<void> {
    if (!signInLink.value) return;
    try {
      await copy(signInLink.value);
      toast.success("Sign-in link copied", {
        description: `Anyone with an account in ${session.workspace?.companyName} can use it to sign in.`,
      });
    } catch {
      toast.error("Couldn't copy the link", { description: signInLink.value });
    }
  }

  function signOut(): void {
    session.end("signed-out");
    toast("You've been signed out", { description: "See you next time." });
  }

  return { signInLink, copySignInLink, signOut };
}
