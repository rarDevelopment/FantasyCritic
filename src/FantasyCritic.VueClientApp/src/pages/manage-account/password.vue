<template>
  <section>
    <h2>{{ hasPassword === false ? 'Set your password' : 'Change password' }}</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="hasPassword === null && !load.errorInfo" />
    <div v-else-if="hasPassword" class="text-well">
      <form @submit.prevent="changePassword">
        <div class="mb-3">
          <label for="old-password" class="form-label">Current password</label>
          <input id="old-password" v-model="oldPassword" type="password" autocomplete="current-password" class="form-control" />
        </div>
        <div class="mb-3">
          <label for="new-password" class="form-label">New password</label>
          <input id="new-password" v-model="newPassword" type="password" autocomplete="new-password" class="form-control" />
        </div>
        <div class="mb-3">
          <label for="confirm-password" class="form-label">Confirm new password</label>
          <input id="confirm-password" v-model="confirmPassword" type="password" autocomplete="new-password" class="form-control" />
        </div>
        <b-button type="submit" variant="primary" :disabled="submit.isBusy">Update Password</b-button>
      </form>
    </div>
    <div v-else-if="hasPassword === false" class="text-well">
      <p class="text-info">You do not have a local username/password for this site. Add a local account so you can log in without an external login.</p>
      <form @submit.prevent="setPassword">
        <div class="mb-3">
          <label for="new-password" class="form-label">New password</label>
          <input id="new-password" v-model="newPassword" type="password" autocomplete="new-password" class="form-control" />
        </div>
        <div class="mb-3">
          <label for="confirm-password" class="form-label">Confirm new password</label>
          <input id="confirm-password" v-model="confirmPassword" type="password" autocomplete="new-password" class="form-control" />
        </div>
        <b-button type="submit" variant="primary" :disabled="submit.isBusy">Set Password</b-button>
      </form>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountPassword',
  meta: {
    title: 'Change password'
  }
});

interface PasswordData {
  // Null until known: an account that signs in only with external logins sets a password instead of changing one
  hasPassword: boolean | null;
  oldPassword: string;
  newPassword: string;
  confirmPassword: string;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): PasswordData {
    return {
      hasPassword: null,
      oldPassword: '',
      newPassword: '',
      confirmPassword: '',
      successMessage: null
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.settings(), 'Something went wrong when fetching your account.');
    if (result.ok) {
      this.hasPassword = result.value.hasPassword;
    }
  },
  methods: {
    async changePassword(): Promise<void> {
      this.successMessage = null;
      const request = { oldPassword: this.oldPassword, newPassword: this.newPassword, confirmPassword: this.confirmPassword };
      const result = await this.submit.makeRequest(() => accountManageClient.changePassword(request), 'Something went wrong when changing your password.');
      if (result.ok) {
        this.successMessage = 'Your password has been changed.';
        this.clearPasswords();
      }
    },
    async setPassword(): Promise<void> {
      this.successMessage = null;
      const request = { newPassword: this.newPassword, confirmPassword: this.confirmPassword };
      const result = await this.submit.makeRequest(() => accountManageClient.setPassword(request), 'Something went wrong when setting your password.');
      if (result.ok) {
        this.successMessage = 'Your password has been set.';
        this.clearPasswords();
        this.hasPassword = true;
      }
    },
    clearPasswords(): void {
      this.oldPassword = '';
      this.newPassword = '';
      this.confirmPassword = '';
    }
  }
});
</script>
