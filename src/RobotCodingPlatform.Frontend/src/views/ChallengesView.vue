<template>
  <ChallengeSearch @try="openChallenge" @edit="editChallenge" />
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router';
import ChallengeSearch from '@/components/ChallengeSearch.vue';
import type { Challenge } from '@/types/challenge';

const router = useRouter();

function openChallenge(challenge: Challenge) {
  void router.push({ name: 'challenge-run', params: { id: challenge.id } });
}

function editChallenge(challengeId: string) {
  void router.push({ name: 'challenge-edit', params: { id: challengeId } });
}
</script>
