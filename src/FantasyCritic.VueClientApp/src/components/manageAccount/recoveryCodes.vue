<template>
  <section>
    <h2>Recovery codes</h2>
    <!-- The message about what made them -->
    <slot />
    <b-alert variant="warning" :model-value="true">
      <p>
        <strong>Put these codes in a safe place.</strong>
      </p>
      <p class="mb-0">If you lose your device and don't have the recovery codes you will lose access to your account.</p>
    </b-alert>
    <div class="recovery-codes">
      <code v-for="code in codes" :key="code">{{ code }}</code>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

// New recovery codes, shown once: they come from the answer that made them and aren't kept anywhere else.
export default defineComponent({
  props: {
    codes: { type: Array as PropType<string[]>, required: true }
  }
});
</script>

<style scoped>
.recovery-codes {
  display: grid;
  grid-template-columns: repeat(2, max-content);
  gap: 0.5rem 2rem;
  font-size: 1.1rem;
}
</style>
