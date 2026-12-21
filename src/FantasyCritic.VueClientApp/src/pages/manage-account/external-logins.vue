<template>
  <section>
    <b-alert v-if="statusMessage" :variant="statusMessage.isError ? 'danger' : 'success'" :model-value="true">{{ statusMessage.text }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!logins && !load.errorInfo" />
    <template v-else-if="logins">
      <template v-if="logins.currentLogins.length > 0">
        <h2>Linked Accounts</h2>
        <div class="text-well">
          <ul class="list-unstyled linked-logins">
            <li v-for="login in logins.currentLogins" :key="login.loginProvider" class="linked-login">
              <span :id="`login-provider-${login.loginProvider}`" class="linked-login-name">
                <img v-if="logoFor(login.loginProvider)" :src="logoFor(login.loginProvider)" class="brand-logo" alt="" />
                {{ login.providerDisplayName }}
              </span>
              <b-button
                v-if="logins.canRemoveLogins"
                :id="`remove-login-${login.loginProvider}`"
                variant="secondary"
                size="sm"
                :title="`Remove this ${login.providerDisplayName} login from your account`"
                :disabled="submit.isBusy"
                @click="removeLogin(login.loginProvider)">
                Remove
              </b-button>
            </li>
          </ul>
        </div>
      </template>

      <h2>Link Other Accounts</h2>
      <!-- A real form post, not an API call: linking signs in at the provider, a chain of full-page redirects that ends back here -->
      <form id="link-login-form" method="post" action="/api/AccountManage/LinkLogin" class="text-well link-logins">
        <input type="hidden" name="__RequestVerificationToken" :value="antiforgeryToken" />
        <b-button
          v-for="provider in linkableProviders"
          :id="`link-login-button-${provider.name}`"
          :key="provider.name"
          type="submit"
          variant="secondary"
          name="provider"
          :value="provider.name"
          :title="`Log in using your ${provider.displayName} account`">
          <img :src="provider.logo" class="brand-logo" alt="" />
          {{ provider.linkText }}
        </b-button>
      </form>
    </template>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, getAntiforgeryToken, type ExternalLoginsViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountExternalLogins',
  meta: {
    title: 'Manage your external logins'
  }
});

// The providers a login can be linked from, in the Razor page's order. One the site sets up that isn't here gets no button.
const knownProviders = [
  { name: 'Google', logo: '/img/google.svg', linkText: 'Link Google Account' },
  { name: 'Microsoft', logo: '/img/microsoft.svg', linkText: 'Link Microsoft Account' },
  { name: 'Twitch', logo: '/img/twitch.svg', linkText: 'Link Twitch Account' },
  { name: 'Patreon', logo: '/img/patreon.png', linkText: 'Link Patreon Account' },
  { name: 'Discord', logo: '/img/discord.svg', linkText: 'Link Discord Account' }
];

interface StatusMessage {
  text: string;
  isError: boolean;
}

interface ExternalLoginsData {
  logins: ExternalLoginsViewModel | null;
  antiforgeryToken: string;
  // How the last link went, from the query string the server sent the user back with
  linkOutcome: string | null;
  linkProvider: string | null;
  removedMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): ExternalLoginsData {
    return {
      logins: null,
      antiforgeryToken: '',
      linkOutcome: null,
      linkProvider: null,
      removedMessage: null
    };
  },
  computed: {
    linkableProviders(): ((typeof knownProviders)[number] & { displayName: string })[] {
      const otherProviders = this.logins?.otherProviders ?? [];
      return knownProviders.flatMap((known) => {
        const provider = otherProviders.find((x) => x.name === known.name);
        return provider ? [{ ...known, displayName: provider.displayName }] : [];
      });
    },
    statusMessage(): StatusMessage | null {
      if (this.removedMessage) {
        return { text: this.removedMessage, isError: false };
      }
      switch (this.linkOutcome) {
        case 'added':
          return { text: 'The external login was added.', isError: false };
        case 'not-added':
          return { text: 'The external login was not added. External logins can only be associated with one account.', isError: false };
        case 'failed':
          return { text: `Error: Linking your ${this.providerDisplayName(this.linkProvider)} account was cancelled or could not be completed. Please try again.`, isError: true };
        default:
          return null;
      }
    }
  },
  async created() {
    const { outcome, provider } = this.$route.query;
    if (outcome !== undefined) {
      this.linkOutcome = typeof outcome === 'string' ? outcome : null;
      this.linkProvider = typeof provider === 'string' ? provider : null;
      // So a refresh doesn't show it again
      await this.$router.replace({ name: 'manageAccountExternalLogins' });
    }

    const result = await this.load.makeRequest(() => Promise.all([accountManageClient.externalLogins(), getAntiforgeryToken()]), 'Something went wrong when fetching your external logins.');
    if (result.ok) {
      [this.logins, this.antiforgeryToken] = result.value;
    }
  },
  methods: {
    logoFor(loginProvider: string): string | undefined {
      return knownProviders.find((x) => x.name === loginProvider)?.logo;
    },
    // The server names a failed provider by its scheme; the page shows the name the provider list gives it
    providerDisplayName(name: string | null): string {
      const providers = [...(this.logins?.otherProviders ?? []), ...(this.logins?.currentLogins.map((x) => ({ name: x.loginProvider, displayName: x.providerDisplayName })) ?? [])];
      return providers.find((x) => x.name === name)?.displayName ?? name ?? '';
    },
    async removeLogin(loginProvider: string): Promise<void> {
      this.linkOutcome = null;
      this.removedMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.removeExternalLogin({ loginProvider }), 'Something went wrong when removing your external login.');
      if (!result.ok) {
        return;
      }

      this.removedMessage = 'The external login was removed.';
      const reload = await this.load.makeRequest(() => accountManageClient.externalLogins(), 'Something went wrong when fetching your external logins.');
      if (reload.ok) {
        this.logins = reload.value;
      }
    }
  }
});
</script>

<style scoped>
.linked-logins {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0;
}

.linked-login,
.linked-login-name {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.linked-login {
  justify-content: space-between;
  max-width: 32rem;
}

.link-logins {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.5rem;
}

.brand-logo {
  width: 1.75rem;
  height: 1.75rem;
  padding: 3px;
  background: #fff;
  border-radius: 2px;
}
</style>
