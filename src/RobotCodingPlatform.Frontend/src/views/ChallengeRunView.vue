<template>
  <div class="challenge-run-view">
    <div v-if="isLoading" class="state-message">Загрузка испытания...</div>
    <div v-else-if="errorMessage" class="state-message state-message-error">
      {{ errorMessage }}
    </div>
    <CodeRunner
      v-else-if="challenge"
      :challenge="challenge"
      @exit="exitChallenge"
    />
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import axios from 'axios';
import { api } from '@/api/api';
import CodeRunner from '@/components/CodeRunner.vue';
import type { Challenge } from '@/types/challenge';

const route = useRoute();
const router = useRouter();

const challenge = ref<Challenge | null>(null);
const isLoading = ref(true);
const errorMessage = ref('');

async function loadChallenge() {
  isLoading.value = true;
  errorMessage.value = '';

  try {
    const { data } = await api.get<Challenge>(`/challenges/${String(route.params.id)}`);
    challenge.value = data;
  } catch (error) {
    errorMessage.value = describeError(error);
  } finally {
    isLoading.value = false;
  }
}

function describeError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (error.response?.status === 404) return 'Challenge не найден.';
    if (error.response?.status === 401) return 'Требуется авторизация. Пожалуйста, войдите в систему.';

    return error.response?.data?.message || error.response?.data?.error || 'Не удалось загрузить challenge.';
  }

  if (error instanceof Error) return error.message;
  return 'Не удалось загрузить challenge.';
}

function exitChallenge() {
  void router.push({ name: 'challenges' });
}

watch(() => route.params.id, loadChallenge);

onMounted(loadChallenge);
</script>

<style scoped>
.challenge-run-view {
  width: 100%;
  display: flex;
  justify-content: center;
}

.state-message {
  width: 92%;
  max-width: 960px;
  padding: 40px;
  background-color: white;
  border-radius: 16px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.1);
  color: #555;
  font-size: 15px;
}

.state-message-error {
  background-color: #f8d7da;
  color: #721c24;
}
</style>
