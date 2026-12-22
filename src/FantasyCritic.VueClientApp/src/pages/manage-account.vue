<template>
  <header class="page-header">
    <h1 id="manage-account-heading">Manage your account</h1>
  </header>
  <nav aria-labelledby="manage-account-heading">
    <ul class="nav nav-pills manage-account-nav">
      <li v-for="section in sections" :key="section.text" class="nav-item">
        <router-link :to="{ name: section.route }" class="nav-link" :class="{ active: isCurrent(section) }" :aria-current="isCurrent(section) ? 'page' : undefined">
          <font-awesome-icon :icon="section.icon" fixed-width aria-hidden="true" />
          {{ section.text }}
        </router-link>
      </li>
    </ul>
  </nav>
  <router-view />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { RouteRecordName } from 'vue-router';

import { accountManageClient, ApiException } from '@/api/clients';

definePage({
  meta: {
    title: 'Manage your account'
  }
});

type ManageAccountRouteName =
  | 'manageAccountProfile'
  | 'manageAccountGeneralSettings'
  | 'manageAccountEmail'
  | 'manageAccountPassword'
  | 'manageAccountExternalLogins'
  | 'manageAccountTwoFactorAuthentication'
  | 'manageAccountSupportTicket'
  | 'manageAccountDeleteAccount';

interface ManageAccountSection {
  text: string;
  icon: string;
  route: ManageAccountRouteName;
  // The pages reached from the section's own, under which its pill stays active
  subpages?: RouteRecordName[];
}

export default defineComponent({
  data() {
    return {
      hasExternalLogins: false
    };
  },
  computed: {
    currentRouteName(): RouteRecordName | undefined {
      return this.$route.name;
    },
    sections(): ManageAccountSection[] {
      const sections: ManageAccountSection[] = [
        { text: 'Profile', icon: 'user', route: 'manageAccountProfile' },
        { text: 'General Settings', icon: 'sliders', route: 'manageAccountGeneralSettings' },
        { text: 'Email', icon: 'envelope', route: 'manageAccountEmail' },
        { text: 'Password', icon: 'key', route: 'manageAccountPassword' }
      ];
      if (this.hasExternalLogins) {
        sections.push({ text: 'External Logins', icon: 'link', route: 'manageAccountExternalLogins' });
      }
      sections.push(
        {
          text: 'Two-Factor Authentication',
          icon: 'shield-halved',
          route: 'manageAccountTwoFactorAuthentication',
          subpages: ['manageAccountEnableAuthenticator', 'manageAccountDisable2fa', 'manageAccountResetAuthenticator', 'manageAccountGenerateRecoveryCodes']
        },
        { text: 'Support Ticket', icon: 'life-ring', route: 'manageAccountSupportTicket' },
        { text: 'Delete Account', icon: 'trash', route: 'manageAccountDeleteAccount' }
      );
      return sections;
    }
  },
  methods: {
    // The router marks only the exact page; a section's pill is also current on the pages reached from it
    isCurrent(section: ManageAccountSection): boolean {
      const current = this.currentRouteName;
      return current !== undefined && (section.route === current || (section.subpages?.includes(current) ?? false));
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

/* On a phone, the pills in two equal columns rather than ragged rows */
@media (max-width: 575.98px) {
  .manage-account-nav {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .manage-account-nav .nav-link {
    height: 100%;
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 0.25rem;
    text-align: center;
  }
}
</style>
