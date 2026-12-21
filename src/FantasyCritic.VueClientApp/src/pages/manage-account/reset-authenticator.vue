<template>
  <section>
    <h2>Reset authenticator key</h2>
    <b-alert variant="warning" :model-value="true">
      <p>
        <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
        <strong>If you reset your authenticator key your authenticator app will not work until you reconfigure it.</strong>
      </p>
      <p class="mb-0">This process disables 2FA until you verify your authenticator app. If you do not complete your authenticator app configuration you may lose access to your account.</p>
    </b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <b-button id="reset-authenticator-button" variant="danger" :disabled="submit.isBusy" @click="reset">Reset authenticator key</b-button>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountResetAuthenticator',
  meta: {
    title: 'Reset authenticator key'
  }
});

export default defineComponent({
  setup() {
    return { submit: useRequest() };
  },
  methods: {
    async reset(): Promise<void> {
      const result = await this.submit.makeRequest(() => accountManageClient.resetAuthenticator(), 'Something went wrong when resetting your authenticator key.');
      if (result.ok) {
        // 2FA is off until the new key is set up, so straight on to setting it up
        await this.$router.push({ name: 'manageAccountEnableAuthenticator', query: { outcome: 'reset' } });
      }
    }
  }
});
</script>
