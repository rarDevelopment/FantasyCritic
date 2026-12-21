<template>
  <header class="page-header">
    <h1 id="manage-account-heading">Manage your account</h1>
  </header>
  <nav aria-labelledby="manage-account-heading">
    <ul class="nav nav-pills manage-account-nav">
      <li v-for="section in sections" :key="section.text" class="nav-item">
        <router-link v-if="section.route" :to="section.route" class="nav-link" exact-active-class="active">
          <font-awesome-icon :icon="section.icon" fixed-width aria-hidden="true" />
          {{ section.text }}
        </router-link>
        <a v-else :href="section.href" class="nav-link">
          <font-awesome-icon :icon="section.icon" fixed-width aria-hidden="true" />
          {{ section.text }}
        </a>
      </li>
    </ul>
  </nav>
  <router-view />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteLocationRaw } from 'vue-router';

import { accountManageClient, ApiException } from '@/api/clients';

definePage({
  meta: {
    title: 'Manage your account'
  }
});

interface ManageAccountSection {
  text: string;
  icon: string;
  // A section that's a client page yet has a route; the rest are still the server's Razor pages until they move.
  route?: RouteLocationRaw;
  href?: string;
}

export default defineComponent({
  data() {
    return {
      hasExternalLogins: false
    };
  },
  computed: {
    sections(): ManageAccountSection[] {
      const sections: ManageAccountSection[] = [
        { text: 'Profile', icon: 'user', route: { name: 'manageAccountProfile' } },
        { text: 'General Settings', icon: 'sliders', route: { name: 'manageAccountGeneralSettings' } },
        { text: 'Email', icon: 'envelope', route: { name: 'manageAccountEmail' } },
        { text: 'Password', icon: 'key', route: { name: 'manageAccountPassword' } }
      ];
      if (this.hasExternalLogins) {
        sections.push({ text: 'External logins', icon: 'link', href: '/Account/Manage/ExternalLogins' });
      }
      sections.push(
        { text: 'Two-factor authentication', icon: 'shield-halved', href: '/Account/Manage/TwoFactorAuthentication' },
        { text: 'Support Ticket', icon: 'life-ring', href: '/Account/Manage/SupportTicket' },
        { text: 'Delete Account', icon: 'trash', href: '/Account/Manage/DeletePersonalData' }
      );
      return sections;
    }
  },
  async created() {
    // External logins has a section only when the site has providers set up, or the user already has a login. Without
    // the answer the section is left out, as it is when there are none.
    try {
      const externalLogins = await accountManageClient.externalLogins();
      this.hasExternalLogins = externalLogins.currentLogins.length > 0 || externalLogins.otherProviders.length > 0;
    } catch (error) {
      if (!(error instanceof ApiException)) {
        throw error;
      }
    }
  }
});
</script>

<style scoped>
.manage-account-nav {
  gap: 0.25rem;
  margin-bottom: 1rem;
}
</style>
