<template>
  <recoveryCodes v-if="recoveryCodes" :codes="recoveryCodes">
    <b-alert variant="success" :model-value="true">Your authenticator app has been verified.</b-alert>
  </recoveryCodes>
  <section v-else>
    <h2>Configure authenticator app</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="!setup && !load.errorInfo" />
    <div v-else-if="setup" class="text-well">
      <p>To use an authenticator app go through the following steps:</p>
      <ol>
        <li>
          <p>
            Download a two-factor authenticator app like Microsoft Authenticator for
            <a href="https://go.microsoft.com/fwlink/?Linkid=825072">Android</a> and <a href="https://go.microsoft.com/fwlink/?Linkid=825073">iOS</a> or Google Authenticator for
            <a href="https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2&amp;hl=en">Android</a> and
            <a href="https://itunes.apple.com/us/app/google-authenticator/id388497605?mt=8">iOS</a>.
          </p>
        </li>
        <li>
          <p>
            Scan the QR Code or enter this key
            <kbd>{{ setup.sharedKey }}</kbd>
            into your two factor authenticator app. Spaces and casing do not matter.
          </p>
          <b-alert variant="info" :model-value="true">
            Learn how to
            <a href="https://go.microsoft.com/fwlink/?Linkid=852423">enable QR code generation</a>.
          </b-alert>
          <qrCode :text="setup.authenticatorUri" class="mb-3" />
        </li>
        <li>
          <p>Once you have scanned the QR code or input the key above, your two factor authentication app will provide you with a unique code. Enter the code in the confirmation box below.</p>
          <form id="send-code" @submit.prevent="verify">
            <div class="mb-3">
              <label for="verification-code" class="form-label">Verification Code</label>
              <input id="verification-code" v-model="code" type="text" inputmode="numeric" autocomplete="off" class="form-control" />
            </div>
            <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
            <b-button type="submit" variant="primary" :disabled="submit.isBusy">Verify</b-button>
          </form>
        </li>
      </ol>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, type AuthenticatorSetupViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import QrCode from '@/components/generic/qrCode.vue';
import RecoveryCodes from '@/components/manageAccount/recoveryCodes.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountEnableAuthenticator',
  meta: {
    title: 'Configure authenticator app'
  }
});

// What the 2FA pages that send the user here did, named in the query string
const outcomeMessages: Record<string, string> = {
  reset: 'Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.'
};

interface EnableAuthenticatorData {
  // The key is a secret: it stays in this page and goes when the page is left
  setup: AuthenticatorSetupViewModel | null;
  code: string;
  recoveryCodes: string[] | null;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner,
    QrCode,
    RecoveryCodes
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): EnableAuthenticatorData {
    return {
      setup: null,
      code: '',
      recoveryCodes: null,
      successMessage: null
    };
  },
  async created() {
    const outcome = this.$route.query.outcome;
    if (outcome !== undefined) {
      this.successMessage = typeof outcome === 'string' ? (outcomeMessages[outcome] ?? null) : null;
      // So a refresh doesn't show it again
      await this.$router.replace({ name: 'manageAccountEnableAuthenticator' });
    }

    const result = await this.load.makeRequest(() => accountManageClient.authenticatorSetup(), 'Something went wrong when fetching your authenticator key.');
    if (result.ok) {
      this.setup = result.value;
    }
  },
  methods: {
    async verify(): Promise<void> {
      const result = await this.submit.makeRequest(() => accountManageClient.verifyAuthenticator({ code: this.code }), 'Something went wrong when verifying your code.');
      if (!result.ok) {
        return;
      }

      if (result.value.recoveryCodes) {
        // The user had none, so verifying made some: shown here, once
        this.recoveryCodes = result.value.recoveryCodes;
        this.setup = null;
        return;
      }

      await this.$router.push({ name: 'manageAccountTwoFactorAuthentication', query: { outcome: 'verified' } });
    }
  }
});
</script>
