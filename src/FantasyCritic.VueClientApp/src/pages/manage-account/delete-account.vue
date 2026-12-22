<template>
  <section>
    <h2>Delete Personal Data</h2>
    <b-alert variant="danger" :model-value="true">
      <h3 class="h4">
        <font-awesome-icon icon="exclamation-triangle" aria-hidden="true" />
        Warning!
      </h3>
      <div>Deleting your account is not reversible. If you click this button, the following will occur:</div>
      <ul class="mb-0">
        <li>All of your Royale Publishers will be deleted.</li>
        <li>Any publishers you have in a normal league will be marked as 'Deleted', but the games will remain, as to not affect the other players.</li>
        <li>Any outstanding drops or bids you have made will be cancelled.</li>
        <li>All of your personal information, including display name, email address, and hashed password, will be deleted.</li>
        <li>You will not be able to log in anymore.</li>
      </ul>
    </b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="hasPassword === null && !load.errorInfo" />
    <div v-else-if="hasPassword !== null" class="text-well">
      <p>If you are sure, type your password into the box below and click the button.</p>
      <form id="delete-user" @submit.prevent="deleteAccount">
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
        <div v-if="hasPassword" class="mb-3">
          <label for="delete-password" class="form-label">Password</label>
          <input id="delete-password" v-model="password" type="password" autocomplete="current-password" class="form-control" />
        </div>
        <b-button type="submit" variant="danger" :disabled="submit.isBusy || deleted">Delete My Account</b-button>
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
  name: 'manageAccountDeleteAccount',
  meta: {
    title: 'Delete Personal Data'
  }
});

interface DeleteAccountData {
  // Null until known: an account that signs in only with external logins has no password to type
  hasPassword: boolean | null;
  password: string;
  deleted: boolean;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): DeleteAccountData {
    return {
      hasPassword: null,
      password: '',
      deleted: false
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.settings(), 'Something went wrong when fetching your account.');
    if (result.ok) {
      this.hasPassword = result.value.hasPassword;
    }
  },
  methods: {
    async deleteAccount(): Promise<void> {
      const request = { password: this.hasPassword ? this.password : undefined };
      const result = await this.submit.makeRequest(() => accountManageClient.deleteAccount(request), 'Something went wrong when deleting your account.');
      if (result.ok) {
        // The server has signed the user out, so start the site afresh, as the Razor page's redirect home did
        this.deleted = true;
        window.location.assign('/');
      }
    }
  }
});
</script>
