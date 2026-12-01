<template>
  <ChallengeCreate @created="onCreated" />
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router';
import ChallengeCreate from '@/components/ChallengeCreate.vue';

const router = useRouter();

function onCreated() {
  void router.push({ name: 'challenges' });
}
</script>
