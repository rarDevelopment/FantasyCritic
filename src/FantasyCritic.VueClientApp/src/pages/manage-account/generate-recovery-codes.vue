<template>
  <recoveryCodes v-if="recoveryCodes" :codes="recoveryCodes">
    <b-alert variant="success" :model-value="true">You have generated new recovery codes.</b-alert>
  </recoveryCodes>
  <section v-else>
    <h2>Generate two-factor authentication (2FA) recovery codes</h2>
    <b-alert variant="warning" :model-value="true">
      <p>
        <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
        <strong>Put these codes in a safe place.</strong>
      </p>
      <p>If you lose your device and don't have the recovery codes you will lose access to your account.</p>
      <p class="mb-0">
        Generating new recovery codes does not change the keys used in authenticator apps. If you wish to change the key used in an authenticator app you should
        <router-link :to="{ name: 'manageAccountResetAuthenticator' }">reset your authenticator keys.</router-link>
      </p>
    </b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <b-button variant="danger" :disabled="submit.isBusy" @click="generate">Generate Recovery Codes</b-button>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import RecoveryCodes from '@/components/manageAccount/recoveryCodes.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountGenerateRecoveryCodes',
  meta: {
    title: 'Generate two-factor authentication (2FA) recovery codes'
  }
});

interface GenerateRecoveryCodesData {
  // Shown once, here: never kept anywhere else
  recoveryCodes: string[] | null;
}

export default defineComponent({
  components: {
    RecoveryCodes
  },
  setup() {
    return { submit: useRequest() };
  },
  data(): GenerateRecoveryCodesData {
    return {
      recoveryCodes: null
    };
  },
  methods: {
    async generate(): Promise<void> {
      const result = await this.submit.makeRequest(() => accountManageClient.generateRecoveryCodes(), 'Something went wrong when generating your recovery codes.');
      if (result.ok && result.value.recoveryCodes) {
        this.recoveryCodes = result.value.recoveryCodes;
      }
    }
  }
});
</script>
