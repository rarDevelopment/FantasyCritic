<template>
  <!-- Hidden from screen readers, which can't scan it: whatever shows one must give its text beside it too. -->
  <svg :viewBox="`0 0 ${sideInModules} ${sideInModules}`" :width="size" :height="size" shape-rendering="crispEdges" aria-hidden="true" class="qr-code">
    <rect :width="sideInModules" :height="sideInModules" fill="#fff" />
    <path :d="darkModulesPath" fill="#000" />
  </svg>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import qrcode from 'qrcode-generator';

// The blank border scanners need around the code, in modules
const quietZone = 4;

export default defineComponent({
  props: {
    text: { type: String, required: true },
    // In pixels, quiet zone included
    size: { type: Number, default: 150 }
  },
  computed: {
    code(): ReturnType<typeof qrcode> {
      // The smallest version that fits, with the most error correction, as the Razor page's qrcodejs drew it
      const code = qrcode(0, 'H');
      code.addData(this.text);
      code.make();
      return code;
    },
    sideInModules(): number {
      return this.code.getModuleCount() + quietZone * 2;
    },
    // One square per dark module, all in one path
    darkModulesPath(): string {
      const moduleCount = this.code.getModuleCount();
      const squares: string[] = [];
      for (let row = 0; row < moduleCount; row++) {
        for (let column = 0; column < moduleCount; column++) {
          if (this.code.isDark(row, column)) {
            squares.push(`M${column + quietZone} ${row + quietZone}h1v1h-1z`);
          }
        }
      }
      return squares.join('');
    }
  }
});
</script>
