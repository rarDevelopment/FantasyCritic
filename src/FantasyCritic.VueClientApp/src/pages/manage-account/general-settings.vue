<template>
  <section>
    <h2>Change General Settings</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <loadingSpinner v-if="!loaded && !load.errorInfo" />
    <div v-else-if="loaded" class="text-well">
      <form @submit.prevent="save">
        <div class="mb-3">
          <b-form-checkbox id="show-decimal-points" v-model="showDecimalPoints" switch role="switch" aria-describedby="show-decimal-points-help">Show Decimal Points on League Page</b-form-checkbox>
          <div id="show-decimal-points-help" class="form-text">If you select this option, games on league pages will be shown with decimal points.</div>
        </div>
        <b-button type="submit" variant="primary" :disabled="submit.isBusy">Change Settings</b-button>
      </form>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountGeneralSettings',
  meta: {
    title: 'Change General Settings'
  }
});

interface GeneralSettingsData {
  loaded: boolean;
  showDecimalPoints: boolean;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest(), authStore: useAuthStore() };
  },
  data(): GeneralSettingsData {
    return {
      loaded: false,
      showDecimalPoints: false,
      successMessage: null
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => accountManageClient.settings(), 'Something went wrong when fetching your settings.');
    if (result.ok) {
      this.showDecimalPoints = result.value.showDecimalPoints;
      this.loaded = true;
    }
  },
  methods: {
    async save(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.updateGeneralSettings({ showDecimalPoints: this.showDecimalPoints }), 'Something went wrong when updating your settings.');
      if (result.ok) {
        this.successMessage = 'Settings Updated.';
        await this.authStore.reloadUser();
      }
    }
  }
});
</script>
