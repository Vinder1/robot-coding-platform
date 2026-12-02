<template>
  <ChallengeCreate
    :challenge-id="challengeId"
    @saved="onSaved"
    @cancel="onCancel"
  />
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router';
import ChallengeCreate from '@/components/ChallengeCreate.vue';

defineProps<{
  challengeId: string;
}>();

const router = useRouter();

function onSaved() {
  void router.push({ name: 'challenges' });
}

function onCancel() {
  void router.push({ name: 'challenges' });
}
</script>
