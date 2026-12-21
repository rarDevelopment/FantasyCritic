<template>
  <section>
    <h2>Profile</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!settings && !load.errorInfo" />
    <div v-else-if="settings" class="text-well">
      <form @submit.prevent="save">
        <div class="mb-3">
          <label for="display-name" class="form-label">Display Name</label>
          <div class="input-group">
            <input id="display-name" v-model="displayName" type="text" class="form-control" />
            <span class="input-group-text">
              #{{ settings.displayNumber }}
              <span
                v-b-popover.hover.focus.top="{
                  title: `What's this?`,
                  body: 'Your display number only matters if someone else has the same display name - so your friends can be sure to invite the right user to their league.'
                }"
                role="img"
                aria-label="What's this?"
                tabindex="0"
                class="ms-2">
                <font-awesome-icon icon="question-circle" size="lg" class="text-info" />
              </span>
            </span>
          </div>
        </div>
        <b-button type="submit" variant="primary" :disabled="submit.isBusy">Save</b-button>
      </form>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, type AccountSettingsViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountProfile',
  meta: {
    title: 'Profile'
  }
});

interface ProfileData {
  settings: AccountSettingsViewModel | null;
  displayName: string;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest(), authStore: useAuthStore() };
  },
  data(): ProfileData {
    return {
      settings: null,
      displayName: '',
      successMessage: null
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.settings(), 'Something went wrong when fetching your profile.');
    if (result.ok) {
      this.settings = result.value;
      this.displayName = result.value.displayName;
    }
  },
  methods: {
    async save(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.updateProfile({ displayName: this.displayName }), 'Something went wrong when updating your profile.');
      if (result.ok) {
        this.successMessage = 'Your profile has been updated';
        await this.authStore.reloadUser();
      }
    }
  }
});
</script>
