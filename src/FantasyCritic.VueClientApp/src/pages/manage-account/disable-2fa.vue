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
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <b-button variant="danger" :disabled="submit.isBusy" @click="disable">Disable 2FA</b-button>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountDisable2fa',
  meta: {
    title: 'Disable two-factor authentication (2FA)'
  }
});

export default defineComponent({
  setup() {
    return { submit: useRequest() };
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
