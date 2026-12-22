<template>
  <section>
    <h2>Disable two-factor authentication (2FA)</h2>
    <b-alert variant="warning" :model-value="true">
      <p>
        <strong>This action only disables 2FA.</strong>
      </p>
      <p class="mb-0">
        Disabling 2FA does not change the keys used in authenticator apps. If you wish to change the key used in an authenticator app you should
        <router-link :to="{ name: 'manageAccountResetAuthenticator' }">reset your authenticator keys.</router-link>
      </p>
    </b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!isTwoFactorEnabled && !load.errorInfo" />
    <b-button v-else-if="isTwoFactorEnabled" variant="danger" :disabled="submit.isBusy" @click="disable">Disable 2FA</b-button>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountDisable2fa',
  meta: {
    title: 'Disable two-factor authentication (2FA)'
  }
});

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data() {
    return {
      isTwoFactorEnabled: false
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.twoFactorStatus(), 'Something went wrong when fetching your two-factor authentication settings.');
    if (!result.ok) {
      return;
    }

    // Nothing to disable: back to Two-factor authentication, as the old page wouldn't open either. Replace, so Back doesn't return here.
    if (!result.value.isTwoFactorEnabled) {
      await this.$router.replace({ name: 'manageAccountTwoFactorAuthentication' });
      return;
    }

    this.isTwoFactorEnabled = true;
  },
  methods: {
    async disable(): Promise<void> {
      const result = await this.submit.makeRequest(() => accountManageClient.disableTwoFactor(), 'Something went wrong when disabling two-factor authentication.');
      if (result.ok) {
        await this.$router.push({ name: 'manageAccountTwoFactorAuthentication', query: { outcome: 'disabled' } });
      }
    }
  }
});
</script>
