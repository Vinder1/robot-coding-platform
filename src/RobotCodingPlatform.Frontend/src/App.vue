<template>
  <div id="app">
    <header class="app-header">
      <h1>Robot Coding Platform</h1>
      <p>Добро пожаловать в платформу!</p>
    </header>

    <!-- Пока профиль загружается, не показываем вкладки, зависящие от роли -->
    <div v-if="!authStore.isInitialized" class="loading-state">Загрузка профиля...</div>

    <!-- Кнопки входа и регистрации -->
    <div v-else-if="!authStore.isLoggedIn" class="auth-buttons">
      <button @click="authStore.showLoginOverlay = true" class="btn btn-login">Войти</button>
      <button @click="authStore.showRegisterOverlay = true" class="btn btn-register">Зарегистрироваться</button>
    </div>

    <!-- Навигация и текущее окно -->
    <template v-else>
      <nav class="window-tabs" role="tablist" aria-label="Окна платформы">
        <RouterLink
          class="window-tab"
          :class="{ active: isActive('code') }"
          :aria-selected="isActive('code')"
          role="tab"
          :to="{ name: 'code' }"
        >
          Редактор кода
        </RouterLink>
        <RouterLink
          class="window-tab"
          :class="{ active: isActive('profile') }"
          :aria-selected="isActive('profile')"
          role="tab"
          :to="{ name: 'profile' }"
        >
          Профиль
        </RouterLink>
        <RouterLink
          class="window-tab"
          :class="{ active: isChallengesActive() }"
          :aria-selected="isChallengesActive()"
          role="tab"
          :to="{ name: 'challenges' }"
        >
          Поиск испытания
        </RouterLink>
        <RouterLink
          v-if="authStore.isAdmin"
          class="window-tab"
          :class="{ active: isActive('challenge-create') }"
          :aria-selected="isActive('challenge-create')"
          role="tab"
          :to="{ name: 'challenge-create' }"
        >
          Создание испытания
        </RouterLink>
        <RouterLink
          v-if="authStore.isAdmin && isActive('challenge-edit')"
          class="window-tab"
          :class="{ active: isActive('challenge-edit') }"
          :aria-selected="isActive('challenge-edit')"
          role="tab"
          :to="{ name: 'challenge-edit', params: { id: route.params.id } }"
        >
          Редактирование испытания
        </RouterLink>
        <RouterLink
          v-if="authStore.isAdmin"
          class="window-tab"
          :class="{ active: isActive('admin') }"
          :aria-selected="isActive('admin')"
          role="tab"
          :to="{ name: 'admin' }"
        >
          Админ-панель
        </RouterLink>
        <RouterLink
          v-if="authStore.isAdmin"
          class="window-tab"
          :class="{ active: isActive('statistics') }"
          :aria-selected="isActive('statistics')"
          role="tab"
          :to="{ name: 'statistics' }"
        >
          Статистика
        </RouterLink>
      </nav>

      <main class="window">
        <RouterView v-slot="{ Component }">
          <KeepAlive>
            <component :is="Component" />
          </KeepAlive>
        </RouterView>
      </main>
    </template>

    <LogInOverlay />
    <SignUpOverlay />
  </div>
</template>

<script setup lang="ts">
import { watch } from 'vue';
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router';
import SignUpOverlay from './components/SignUpOverlay.vue';
import LogInOverlay from './components/LogInOverlay.vue';
import { useAuthStore } from './stores/authStore.ts';

const authStore = useAuthStore();
void authStore.ensureInitialized();

const route = useRoute();
const router = useRouter();

function isActive(name: string): boolean {
  return route.name === name;
}

function isChallengesActive(): boolean {
  return route.name === 'challenges' || route.name === 'challenge-run';
}

// После выхода из аккаунта возвращаемся на публичную страницу
watch(
  () => authStore.isLoggedIn,
  (isLoggedIn) => {
    if (!isLoggedIn) {
      void router.push({ name: 'home' });
    } else if (route.name === 'home') {
      void router.push({ name: 'code' });
    }
  }
);

// Если роль администратора сняли, закрываем админские маршруты
watch(
  () => authStore.isAdmin,
  (isAdminNow) => {
    if (!isAdminNow && route.meta.requiresAdmin) {
      void router.push({ name: 'code' });
    }
  }
);
</script>

<style scoped>
#app {
  font-family: Arial, sans-serif;
  text-align: center;
  padding: 40px;
  max-width: 1200px;
  margin: 0 auto;
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
}

.app-header h1 {
  color: #333;
  margin: 0 0 20px 0;
}

.app-header p {
  color: #666;
  line-height: 1.6;
  margin: 0 0 30px 0;
}

/* Кнопки */
.auth-buttons {
  display: flex;
  gap: 20px;
  justify-content: center;
  margin-top: 30px;
}

.loading-state {
  margin-top: 30px;
  color: #777;
  font-size: 15px;
}

.btn {
  padding: 12px 30px;
  font-size: 16px;
  border: none;
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.3s ease;
  font-weight: 500;
}

.btn-login {
  background-color: var(--accent);
  color: var(--accent-contrast);
}

.btn-login:hover {
  background-color: var(--accent-strong);
}

.btn-register {
  background-color: var(--accent-soft-button);
  color: #333;
}

.btn-register:hover {
  background-color: var(--accent-soft-button-hover);
}

/* Переключение окон */
.window-tabs {
  display: inline-flex;
  gap: 4px;
  padding: 4px;
  background-color: #eef1f5;
  border-radius: 12px;
  margin-bottom: 24px;
}

.window-tab {
  display: inline-flex;
  align-items: center;
  padding: 10px 24px;
  border: none;
  border-radius: 9px;
  background-color: transparent;
  color: #555;
  font-family: inherit;
  font-size: 15px;
  font-weight: 600;
  text-decoration: none;
  cursor: pointer;
  transition: all 0.2s ease;
}

.window-tab:hover {
  color: var(--accent-text);
}

.window-tab.active {
  background-color: white;
  color: var(--accent-text);
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.12);
}

.window {
  display: flex;
  justify-content: center;
  width: 100%;
}

@media (max-width: 600px) {
  #app {
    padding: 24px 16px;
  }

  .auth-buttons {
    flex-direction: column;
    width: 100%;
  }

  .btn {
    width: 100%;
  }

  .window-tabs {
    display: flex;
    width: 100%;
  }

  .window-tab {
    flex: 1;
    padding: 10px 12px;
  }
}
</style>
