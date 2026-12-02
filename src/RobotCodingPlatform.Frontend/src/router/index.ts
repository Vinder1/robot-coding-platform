import { createRouter, createWebHistory } from 'vue-router';
import HomeView from '@/views/HomeView.vue';
import CodeView from '@/views/CodeView.vue';
import ChallengesView from '@/views/ChallengesView.vue';
import ChallengeRunView from '@/views/ChallengeRunView.vue';
import ChallengeCreateView from '@/views/ChallengeCreateView.vue';
import ChallengeEditView from '@/views/ChallengeEditView.vue';
import UserInfo from '@/components/UserInfo.vue';
import AdminPanel from '@/components/AdminPanel.vue';
import StatisticsPanel from '@/components/StatisticsPanel.vue';
import { useAuthStore } from '@/stores/authStore';

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/',
      name: 'home',
      component: HomeView,
      meta: {
        title: 'Robot Coding Platform',
        requiresAuth: false
      }
    },
    {
      path: '/code',
      name: 'code',
      component: CodeView,
      meta: {
        title: 'Редактор кода',
        requiresAuth: true
      }
    },
    {
      path: '/challenges',
      name: 'challenges',
      component: ChallengesView,
      meta: {
        title: 'Поиск испытания',
        requiresAuth: true
      }
    },
    {
      path: '/challenges/new',
      name: 'challenge-create',
      component: ChallengeCreateView,
      meta: {
        title: 'Создание challenge',
        requiresAuth: true,
        requiresAdmin: true
      }
    },
    {
      path: '/challenges/:id/edit',
      name: 'challenge-edit',
      component: ChallengeEditView,
      props: (route) => ({ challengeId: String(route.params.id) }),
      meta: {
        title: 'Редактирование challenge',
        requiresAuth: true,
        requiresAdmin: true
      }
    },
    {
      path: '/challenges/:id/run',
      name: 'challenge-run',
      component: ChallengeRunView,
      meta: {
        title: 'Прохождение испытания',
        requiresAuth: true
      }
    },
    {
      path: '/profile',
      name: 'profile',
      component: UserInfo,
      meta: {
        title: 'Профиль',
        requiresAuth: true
      }
    },
    {
      path: '/admin',
      name: 'admin',
      component: AdminPanel,
      meta: {
        title: 'Админ-панель',
        requiresAuth: true,
        requiresAdmin: true
      }
    },
    {
      path: '/statistics',
      name: 'statistics',
      component: StatisticsPanel,
      meta: {
        title: 'Статистика',
        requiresAuth: true,
        requiresAdmin: true
      }
    },
    {
      path: '/:pathMatch(.*)*',
      redirect: { name: 'home' }
    }
  ]
});

router.beforeEach(async (to) => {
  const authStore = useAuthStore();
  await authStore.ensureInitialized();

  if (to.meta.requiresAuth && !authStore.isLoggedIn) {
    return { name: 'home' };
  }

  if (to.name === 'home' && authStore.isLoggedIn) {
    return { name: 'code' };
  }

  if (to.meta.requiresAdmin && !authStore.isAdmin) {
    return { name: 'code' };
  }

  return true;
});

router.afterEach((to) => {
  const title = typeof to.meta.title === 'string' ? to.meta.title : null;
  document.title = title ? `${title} — Robot Coding Platform` : 'Robot Coding Platform';
});

// Обработка глобальных ошибок маршрутизации
router.onError((error) => {
  if (error.message?.includes('401')) {
    console.log('Авторизация не пройдена');
  }
});

export default router;
