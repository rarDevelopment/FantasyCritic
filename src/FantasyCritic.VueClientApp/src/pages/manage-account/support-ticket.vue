<template>
  <section>
    <h2>Support Ticket</h2>
    <b-alert v-if="successMessage" variant="success" :model-value="true">{{ successMessage }}</b-alert>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="!tickets && !load.errorInfo" />
    <template v-else-if="tickets">
      <template v-if="tickets.activeTicket">
        <b-alert variant="info" :model-value="true">
          <div class="mb-2">
            <strong>Support verification code:</strong>
            <span class="verification-code ms-2">{{ tickets.activeTicket.verificationCode }}</span>
          </div>
          <p>Most of the time, I (Steve Fallon/elitefusion) help users over email or Discord. When you reach out there, you can give me this code to prove that you are the owner of the account.</p>
          <p class="mb-0">
            The only person with the power to do anything with your account is me, Steve Fallon, so you should only share this code with
            <strong>steve.fallon@fantasycritic.games</strong>
            or
            <strong>Elitefusion</strong>
            on Discord.
          </p>
        </b-alert>

        <div v-if="tickets.activeTicket.openedByUser" class="text-well">
          <h3>Your issue</h3>
          <form id="edit-support-ticket-form" @submit.prevent="editTicket">
            <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
            <div class="mb-3">
              <label for="issue-description" class="form-label">What do you need help with?</label>
              <textarea id="issue-description" v-model="issueDescription" class="form-control" rows="4"></textarea>
            </div>
            <b-button type="submit" variant="primary" :disabled="submit.isBusy">Update issue</b-button>
          </form>
          <b-button id="close-support-ticket" variant="warning" class="mt-3" :disabled="submit.isBusy" @click="closeTicket">Close support ticket</b-button>
        </div>
        <b-alert v-else variant="secondary" :model-value="true">This ticket was opened by support staff, so issue edits and closing are handled by support.</b-alert>
      </template>

      <div v-else class="text-well">
        <h3>Open a support ticket</h3>
        <p>Describe what you need help with. Note that you can only have one open ticket at a time.</p>
        <form id="support-ticket-form" @submit.prevent="openTicket">
          <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
          <div class="mb-3">
            <label for="issue-description" class="form-label">What do you need help with?</label>
            <textarea id="issue-description" v-model="issueDescription" class="form-control" rows="4"></textarea>
          </div>
          <b-button type="submit" variant="primary" :disabled="submit.isBusy">Open support ticket</b-button>
        </form>
      </div>

      <template v-if="tickets.resolvedTickets.length > 0">
        <h2>Resolved tickets</h2>
        <ol class="list-unstyled">
          <li v-for="(ticket, index) in tickets.resolvedTickets" :key="index" class="text-well">
            <div class="small text-muted mb-2">
              <div>Opened {{ formatDateTime(ticket.openedAt) }}</div>
              <div>Closed {{ formatDateTime(ticket.closedAt) }}</div>
            </div>
            <h3>Your issue</h3>
            <p class="ticket-text">{{ ticket.issueDescription }}</p>
            <h3>Resolution</h3>
            <p class="ticket-text mb-0">{{ ticket.resolutionNotes?.trim() || 'No resolution notes provided.' }}</p>
          </li>
        </ol>
      </template>
    </template>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import { accountManageClient, type SupportTicketsViewModel } from '@/api/clients';
import { formatDateTime } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'manageAccountSupportTicket',
  meta: {
    title: 'Support Ticket'
  }
});

interface SupportTicketData {
  tickets: SupportTicketsViewModel | null;
  issueDescription: string;
  successMessage: string | null;
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    return { load: useRequest(), submit: useRequest() };
  },
  data(): SupportTicketData {
    return {
      tickets: null,
      issueDescription: '',
      successMessage: null
    };
  },
  async created() {
    await this.loadTickets();
  },
  methods: {
    formatDateTime,
    async loadTickets(): Promise<void> {
      const result = await this.load.makeRequest(() => accountManageClient.supportTickets(), 'Something went wrong when fetching your support tickets.');
      if (result.ok) {
        this.tickets = result.value;
        this.issueDescription = result.value.activeTicket?.issueDescription ?? '';
      }
    },
    async openTicket(): Promise<void> {
      this.successMessage = null;
      const request = { issueDescription: this.issueDescription };
      const result = await this.submit.makeRequest(() => accountManageClient.openSupportTicket(request), 'Something went wrong when opening your support ticket.');
      if (result.ok) {
        this.successMessage = 'Your support ticket was created. Use the verification code below when you contact support.';
        await this.loadTickets();
      }
    },
    async editTicket(): Promise<void> {
      this.successMessage = null;
      const request = { issueDescription: this.issueDescription };
      const result = await this.submit.makeRequest(() => accountManageClient.editSupportTicket(request), 'Something went wrong when updating your support ticket.');
      if (result.ok) {
        this.successMessage = 'Your support ticket issue was updated.';
        await this.loadTickets();
      }
    },
    async closeTicket(): Promise<void> {
      this.successMessage = null;
      const result = await this.submit.makeRequest(() => accountManageClient.closeSupportTicket(), 'Something went wrong when closing your support ticket.');
      if (result.ok) {
        this.successMessage = 'Your support ticket has been closed.';
        await this.loadTickets();
      }
    }
  }
});
</script>

<style scoped>
.verification-code {
  font-family: var(--bs-font-monospace);
  font-size: 1.25rem;
  letter-spacing: 0.1em;
}

.ticket-text {
  white-space: pre-line;
}
</style>
