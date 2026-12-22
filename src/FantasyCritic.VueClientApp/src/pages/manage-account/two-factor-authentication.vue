<template>
  <section>
    <h2>Two-factor authentication (2FA)</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!status && !load.errorInfo" />
    <template v-else-if="status">
      <h3>Authenticator app</h3>
      <div class="text-well manage-account-actions">
        <b-button v-if="!status.hasAuthenticator" id="enable-authenticator" :to="{ name: 'manageAccountEnableAuthenticator' }" variant="secondary">Add Authenticator App</b-button>
        <template v-else>
          <b-button id="enable-authenticator" :to="{ name: 'manageAccountEnableAuthenticator' }" variant="secondary">Set Up Authenticator App</b-button>
          <b-button id="reset-authenticator" :to="{ name: 'manageAccountResetAuthenticator' }" variant="secondary">Reset Authenticator App</b-button>
        </template>
      </div>

      <template v-if="status.isTwoFactorEnabled">
        <h3>Recovery codes</h3>
        <div class="text-well">
          <b-alert v-if="status.recoveryCodesLeft === 0" variant="danger" :model-value="true">
            <strong>You have no recovery codes left.</strong>
            <p class="mb-0">
              You must
              <router-link :to="{ name: 'manageAccountGenerateRecoveryCodes' }">generate a new set of recovery codes</router-link>
              before you can log in with a recovery code.
            </p>
          </b-alert>
          <b-alert v-else-if="status.recoveryCodesLeft === 1" variant="danger" :model-value="true">
            <strong>You have 1 recovery code left.</strong>
            <p class="mb-0">
              You can
              <router-link :to="{ name: 'manageAccountGenerateRecoveryCodes' }">generate a new set of recovery codes</router-link>.
            </p>
          </b-alert>
          <b-alert v-else-if="status.recoveryCodesLeft <= 3" variant="warning" :model-value="true">
            <strong>You have {{ status.recoveryCodesLeft }} recovery codes left.</strong>
            <p class="mb-0">
              You should
              <router-link :to="{ name: 'manageAccountGenerateRecoveryCodes' }">generate a new set of recovery codes</router-link>.
            </p>
          </b-alert>
          <b-button :to="{ name: 'manageAccountGenerateRecoveryCodes' }" variant="secondary">Reset Recovery Codes</b-button>
        </div>

        <div class="manage-account-actions">
          <b-button v-if="status.isMachineRemembered" variant="secondary" :disabled="submit.isBusy" @click="forgetBrowser">Forget This Browser</b-button>
          <b-button :to="{ name: 'manageAccountDisable2fa' }" variant="secondary">Disable 2FA</b-button>
        </div>
      </template>
    </template>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, type TwoFactorStatusViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountTwoFactorAuthentication',
  meta: {
    title: 'Two-factor authentication (2FA)'
  }
});

// What the 2FA pages that send the user back here did, named in the query string
const outcomeMessages: Record<string, string> = {
  verified: 'Your authenticator app has been verified.',
  disabled: '2fa has been disabled. You can reenable 2fa when you setup an authenticator app'
};

interface TwoFactorAuthenticationData {
  status: TwoFactorStatusViewModel | null;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): TwoFactorAuthenticationData {
    return {
      status: null,
      successMessage: null
    };
  },
  async created() {
    const outcome = this.$route.query.outcome;
    if (outcome !== undefined) {
      this.successMessage = typeof outcome === 'string' ? (outcomeMessages[outcome] ?? null) : null;
      // So a refresh doesn't show it again
      await this.$router.replace({ name: 'manageAccountTwoFactorAuthentication' });
    }
    await this.loadStatus();
  },
  methods: {
    async loadStatus(): Promise<void> {
      const result = await this.load.makeRequest(() => accountManageClient.twoFactorStatus(), 'Something went wrong when fetching your two-factor authentication settings.');
      if (result.ok) {
        this.status = result.value;
      }
    },
    async forgetBrowser(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.forgetBrowser(), 'Something went wrong when forgetting this browser.');
      if (result.ok) {
        this.successMessage = 'The current browser has been forgotten. When you login again from this browser you will be prompted for your 2fa code.';
        await this.loadStatus();
      }
    }
  }
});
</script>

<style scoped>
.manage-account-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}
</style>
