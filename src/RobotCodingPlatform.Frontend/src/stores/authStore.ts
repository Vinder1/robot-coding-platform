import { auth } from '@/api/auth';
import type { NullableUser } from '@/types/player';
import { defineStore } from 'pinia';
import { computed, ref } from 'vue';
import { profile } from '@/api/profile'

function empty_user() {
  return { id: '', name: '', email: '', role: '', createdAt: '' }
}
function empty_nullable_user() {
  return { user: empty_user(), hasUser: false }
}

export const useAuthStore = defineStore('auth', () => {
  const isLoggedIn = ref(false);
  const isInitialized = ref(false);
  const showLoginModal = ref(false);
  const showRegisterModal = ref(false);
  const user = ref<NullableUser>(empty_nullable_user());

  let initializationPromise: Promise<void> | null = null;

  const isAdmin = computed(
    () => user.value.hasUser && user.value.user.role?.trim().toLowerCase() === 'admin'
  );

  async function initialize() {
    try {
      const signedIn = await auth.isSignedInWithRefresh();

      if (!signedIn) {
        reset();
        return;
      }

      const profileData = await fetchUserProfile();

      // Токен мог остаться от старой сессии (например, после пересоздания БД).
      // Если профиль не получен, сбрасываем авторизацию, иначе профиль остаётся пустым.
      if (!profileData.hasUser) {
        auth.clear();
        reset();
        return;
      }

      user.value = profileData;
      isLoggedIn.value = true;
    } catch (error) {
      console.error('Ошибка инициализации авторизации:', error);
      reset();
    } finally {
      isInitialized.value = true;
    }
  }

  async function fetchUserProfile(): Promise<NullableUser> {
    try {
      const data = await profile.getProfile();
      if (data == null){
        return empty_nullable_user();
      }
      return {
        user: data, hasUser: true,
      };
    } catch (error) {
      console.error('Ошибка получения профиля:', error);
      return empty_nullable_user();
    }
  }

  function reset() {
    isLoggedIn.value = false;
    showLoginModal.value = false;
    showRegisterModal.value = false;
    user.value = empty_nullable_user();
  }

  /** Инициализирует сессию один раз, не дублируя запросы из роутера и App. */
  function ensureInitialized(): Promise<void> {
    if (isInitialized.value) {
      return Promise.resolve();
    }

    initializationPromise ??= initialize().finally(() => {
      initializationPromise = null;
    });

    return initializationPromise;
  }

  return {
    isLoggedIn,
    isInitialized,
    isAdmin,
    showLoginOverlay: showLoginModal,
    showRegisterOverlay: showRegisterModal,
    user,
    initialize,
    ensureInitialized,
    reset
  };
});
