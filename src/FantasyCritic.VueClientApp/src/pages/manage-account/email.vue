<template>
  <section>
    <h2>Manage Email</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!settings && !load.errorInfo" />
    <template v-else-if="settings">
      <div class="text-well">
        <form @submit.prevent="changeEmail">
          <div class="mb-3">
            <div id="current-email-label" class="form-label">Email</div>
            <div role="group" aria-labelledby="current-email-label">
              {{ settings.email }}
              <b-badge v-if="settings.emailConfirmed" variant="success" class="ms-1">✓</b-badge>
              <b-button v-else variant="link" class="p-0 ms-1 align-baseline" :disabled="submit.isBusy" @click="sendVerificationEmail">Send verification email</b-button>
            </div>
          </div>
          <div class="mb-3">
            <label for="new-email" class="form-label">New email</label>
            <input id="new-email" v-model="newEmail" type="email" class="form-control" />
          </div>
          <b-button type="submit" variant="primary" :disabled="submit.isBusy">Change email</b-button>
        </form>
      </div>

      <h2>Email Settings</h2>
      <div class="text-well">
        <form @submit.prevent="changeEmailSettings">
          <p class="fw-bold">What emails would you like to receive from us?</p>
          <div class="mb-3">
            <b-form-checkbox id="send-public-bid-emails" v-model="sendPublicBidEmails" switch role="switch" aria-describedby="send-public-bid-emails-help">Public Bids</b-form-checkbox>
            <div id="send-public-bid-emails-help" class="form-text">
              If you select this option, you will get one email a week at 8PM Eastern on Thursdays that lists all the games being bid on in all your leagues that have public bidding turned on.
            </div>
          </div>
          <b-button type="submit" variant="primary" :disabled="submit.isBusy">Change email settings</b-button>
        </form>
      </div>
    </template>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, type AccountSettingsViewModel } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountEmail',
  meta: {
    title: 'Manage Email'
  }
});

interface EmailData {
  settings: AccountSettingsViewModel | null;
  newEmail: string;
  sendPublicBidEmails: boolean;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): EmailData {
    return {
      settings: null,
      newEmail: '',
      sendPublicBidEmails: false,
      successMessage: null
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.settings(), 'Something went wrong when fetching your email settings.');
    if (result.ok) {
      this.settings = result.value;
      this.newEmail = result.value.email;
      this.sendPublicBidEmails = result.value.sendPublicBidEmails;
    }
  },
  methods: {
    async changeEmail(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.changeEmail({ newEmail: this.newEmail }), 'Something went wrong when changing your email.');
      if (result.ok) {
        this.successMessage = result.value.confirmationSent ? 'Confirmation link to change email sent. Please check your email.' : 'Your email is unchanged.';
      }
    },
    async sendVerificationEmail(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.sendVerificationEmail(), 'Something went wrong when sending your verification email.');
      if (result.ok) {
        this.successMessage = 'Verification email sent. Please check your email.';
      }
    },
    async changeEmailSettings(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(
        () => accountManageClient.updateEmailSettings({ sendPublicBidEmails: this.sendPublicBidEmails }),
        'Something went wrong when changing your email settings.'
      );
      if (result.ok) {
        this.successMessage = 'Email Settings Updated.';
      }
    }
  }
});
</script>
