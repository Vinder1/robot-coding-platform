<template>
  <div class="challenge-create-card">
    <div class="card-header">
      <h2>{{ isEditing ? 'Редактирование испытания' : 'Создание испытания' }}</h2>
      <span class="endpoint-badge">
        {{ isEditing ? `PUT api/challenges/${challengeId}` : 'POST api/challenges' }}
      </span>
    </div>

    <div v-if="isLoadingChallenge" class="loading-message">Загрузка испытания...</div>

    <div v-if="errorMessages.length > 0" class="error-message">
      <div v-for="(message, index) in errorMessages" :key="index">{{ message }}</div>
    </div>

    <div v-if="successMessage" class="success-message">{{ successMessage }}</div>

    <form class="challenge-form" @submit.prevent="submit">
      <div class="form-field">
        <label for="challenge-name">Название</label>
        <input
          id="challenge-name"
          v-model.trim="form.name"
          type="text"
          maxlength="100"
          placeholder="Например, Первый лабиринт"
          :disabled="isSubmitting"
        />
      </div>

      <div class="form-field">
        <label for="challenge-description">Описание</label>
        <textarea
          id="challenge-description"
          v-model="form.description"
          rows="6"
          maxlength="10000"
          placeholder="Большой текст с описанием задания..."
          :disabled="isSubmitting"
        ></textarea>
        <span class="field-hint">{{ form.description.length }} / 10000</span>
      </div>

      <div class="form-grid">
        <div class="form-field">
          <label for="challenge-width">Ширина поля</label>
          <input
            id="challenge-width"
            v-model.number="form.width"
            type="number"
            min="1"
            max="100"
            :disabled="isSubmitting"
          />
        </div>
        <div class="form-field">
          <label for="challenge-height">Высота поля</label>
          <input
            id="challenge-height"
            v-model.number="form.height"
            type="number"
            min="1"
            max="100"
            :disabled="isSubmitting"
          />
        </div>
      </div>

      <fieldset class="points-group" :disabled="isSubmitting">
        <legend>Стартовая точка</legend>
        <div class="form-grid">
          <div class="form-field">
            <label for="challenge-start-x">X</label>
            <input id="challenge-start-x" v-model.number="form.startX" type="number" min="0" />
          </div>
          <div class="form-field">
            <label for="challenge-start-y">Y</label>
            <input id="challenge-start-y" v-model.number="form.startY" type="number" min="0" />
          </div>
        </div>
      </fieldset>

      <fieldset class="points-group" :disabled="isSubmitting">
        <legend>Цель</legend>
        <div class="form-grid">
          <div class="form-field">
            <label for="challenge-goal-x">X</label>
            <input id="challenge-goal-x" v-model.number="form.goalX" type="number" min="0" />
          </div>
          <div class="form-field">
            <label for="challenge-goal-y">Y</label>
            <input id="challenge-goal-y" v-model.number="form.goalY" type="number" min="0" />
          </div>
        </div>
      </fieldset>

      <div class="obstacles-section">
        <div class="obstacles-header">
          <span class="section-title">Препятствия ({{ form.obstacles.length }})</span>
          <button
            type="button"
            class="btn btn-small"
            :disabled="isSubmitting"
            @click="form.obstacles = []"
          >
            Очистить
          </button>
        </div>

        <div class="obstacle-add-row">
          <input
            v-model.number="obstacleDraft.x"
            type="number"
            min="0"
            placeholder="X"
            :disabled="isSubmitting"
          />
          <input
            v-model.number="obstacleDraft.y"
            type="number"
            min="0"
            placeholder="Y"
            :disabled="isSubmitting"
          />
          <button
            type="button"
            class="btn btn-secondary"
            :disabled="isSubmitting"
            @click="addObstacle"
          >
            Добавить
          </button>
        </div>

        <div v-if="form.obstacles.length === 0" class="no-obstacles">Препятствий пока нет.</div>
        <div v-else class="obstacles-list">
          <button
            v-for="(obstacle, index) in form.obstacles"
            :key="`${obstacle.x}:${obstacle.y}`"
            type="button"
            class="obstacle-chip"
            :title="'Удалить препятствие'"
            :disabled="isSubmitting"
            @click="removeObstacle(index)"
          >
            ({{ obstacle.x }}, {{ obstacle.y }}) ×
          </button>
        </div>

        <p class="field-hint">
          Кликните по клетке на карте ниже, чтобы поставить или убрать препятствие.
        </p>

        <div class="map-preview-wrapper">
          <div
            class="map-preview"
            :style="{
              gridTemplateColumns: `repeat(${safeWidth}, minmax(0, 1fr))`,
              width: `${previewWidthPx}px`
            }"
          >
            <button
              v-for="cell in cells"
              :key="`${cell.x}:${cell.y}`"
              type="button"
              class="map-cell"
              :class="cellClass(cell)"
              :title="`(${cell.x}, ${cell.y})`"
              :disabled="isSubmitting"
              @click="toggleObstacle(cell.x, cell.y)"
            ></button>
          </div>
        </div>
      </div>

      <div class="hidden-maps-section">
        <div class="hidden-maps-header">
          <div>
            <span class="section-title">Скрытые карты ({{ form.hiddenMaps.length }})</span>
            <p class="field-hint">
              Опциональны. Пользователь видит только основную карту.
              Скрытые карты исполняются на сервере после основной, и нужны
              для проверки корректности работы алгоритма на разных входных данных.
            </p>
          </div>
          <button
            type="button"
            class="btn btn-secondary"
            :disabled="isSubmitting || form.hiddenMaps.length >= MAX_HIDDEN_MAPS"
            @click="addHiddenMap"
          >
            + Добавить скрытую карту
          </button>
        </div>

        <div v-if="form.hiddenMaps.length === 0" class="no-hidden-maps">
          Скрытых карт нет — испытание будет проверяться только по основной карте.
        </div>

        <div v-else class="hidden-map-list">
          <div
            v-for="(map, mapIndex) in form.hiddenMaps"
            :key="map.uid"
            class="hidden-map-card"
          >
            <div class="hidden-map-head">
              <strong>Скрытая карта {{ mapIndex + 1 }}</strong>
              <button
                type="button"
                class="btn btn-small btn-danger"
                :disabled="isSubmitting"
                @click="removeHiddenMap(mapIndex)"
              >
                Удалить
              </button>
            </div>

            <div class="form-field">
              <label :for="`hidden-map-name-${map.uid}`">Название</label>
              <input
                :id="`hidden-map-name-${map.uid}`"
                v-model.trim="map.name"
                type="text"
                maxlength="100"
                placeholder="Например, Вторая комната"
                :disabled="isSubmitting"
              />
            </div>

            <div class="form-grid">
              <div class="form-field">
                <label :for="`hidden-map-width-${map.uid}`">Ширина поля</label>
                <input
                  :id="`hidden-map-width-${map.uid}`"
                  v-model.number="map.width"
                  type="number"
                  min="1"
                  max="100"
                  :disabled="isSubmitting"
                  @change="normalizeMap(map)"
                />
              </div>
              <div class="form-field">
                <label :for="`hidden-map-height-${map.uid}`">Высота поля</label>
                <input
                  :id="`hidden-map-height-${map.uid}`"
                  v-model.number="map.height"
                  type="number"
                  min="1"
                  max="100"
                  :disabled="isSubmitting"
                  @change="normalizeMap(map)"
                />
              </div>
            </div>

            <div class="form-grid">
              <fieldset class="points-group" :disabled="isSubmitting">
                <legend>Стартовая точка</legend>
                <div class="form-grid">
                  <div class="form-field">
                    <label :for="`hidden-map-start-x-${map.uid}`">X</label>
                    <input
                      :id="`hidden-map-start-x-${map.uid}`"
                      v-model.number="map.startX"
                      type="number"
                      min="0"
                    />
                  </div>
                  <div class="form-field">
                    <label :for="`hidden-map-start-y-${map.uid}`">Y</label>
                    <input
                      :id="`hidden-map-start-y-${map.uid}`"
                      v-model.number="map.startY"
                      type="number"
                      min="0"
                    />
                  </div>
                </div>
              </fieldset>

              <fieldset class="points-group" :disabled="isSubmitting">
                <legend>Цель</legend>
                <div class="form-grid">
                  <div class="form-field">
                    <label :for="`hidden-map-goal-x-${map.uid}`">X</label>
                    <input
                      :id="`hidden-map-goal-x-${map.uid}`"
                      v-model.number="map.goalX"
                      type="number"
                      min="0"
                    />
                  </div>
                  <div class="form-field">
                    <label :for="`hidden-map-goal-y-${map.uid}`">Y</label>
                    <input
                      :id="`hidden-map-goal-y-${map.uid}`"
                      v-model.number="map.goalY"
                      type="number"
                      min="0"
                    />
                  </div>
                </div>
              </fieldset>
            </div>

            <div class="obstacles-section">
              <div class="obstacles-header">
                <span class="section-title">Препятствия ({{ map.obstacles.length }})</span>
                <button
                  type="button"
                  class="btn btn-small"
                  :disabled="isSubmitting"
                  @click="map.obstacles = []"
                >
                  Очистить
                </button>
              </div>

              <div v-if="map.obstacles.length === 0" class="no-obstacles">
                Препятствий пока нет.
              </div>
              <div v-else class="obstacles-list">
                <button
                  v-for="(obstacle, obstacleIndex) in map.obstacles"
                  :key="`${obstacle.x}:${obstacle.y}`"
                  type="button"
                  class="obstacle-chip"
                  title="Удалить препятствие"
                  :disabled="isSubmitting"
                  @click="removeMapObstacle(map, obstacleIndex)"
                >
                  ({{ obstacle.x }}, {{ obstacle.y }}) ×
                </button>
              </div>

              <p class="field-hint">
                Кликните по клетке на карте ниже, чтобы поставить или убрать препятствие.
              </p>

              <div class="map-preview-wrapper">
                <div
                  class="map-preview"
                  :style="{
                    gridTemplateColumns: `repeat(${clampDimension(map.width)}, minmax(0, 1fr))`,
                    width: `${previewWidthFor(map.width)}px`
                  }"
                >
                  <button
                    v-for="cell in cellsFor(map)"
                    :key="`${map.uid}:${cell.x}:${cell.y}`"
                    type="button"
                    class="map-cell"
                    :class="cellClassFor(map, cell)"
                    :title="`(${cell.x}, ${cell.y})`"
                    :disabled="isSubmitting"
                    @click="toggleMapObstacle(map, cell.x, cell.y)"
                  ></button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div class="form-actions">
        <button
          type="submit"
          class="btn btn-primary"
          :disabled="isSubmitting || isLoadingChallenge"
        >
          {{
            isSubmitting
              ? isEditing
                ? 'Сохранение...'
                : 'Создание...'
              : isEditing
                ? 'Сохранить изменения'
                : 'Создать испытание'
          }}
        </button>
        <button
          v-if="isEditing"
          type="button"
          class="btn btn-secondary"
          :disabled="isSubmitting"
          @click="emit('cancel')"
        >
          Отмена
        </button>
        <button
          v-else
          type="button"
          class="btn btn-secondary"
          :disabled="isSubmitting"
          @click="resetForm()"
        >
          Сбросить
        </button>
      </div>
    </form>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import axios from 'axios';
import { api } from '@/api/api';
import type { ChallengeAdmin } from '@/types/challenge';

interface ChallengeObstacle {
  x: number;
  y: number;
}

interface MapDraft {
  width: number;
  height: number;
  startX: number;
  startY: number;
  goalX: number;
  goalY: number;
  obstacles: ChallengeObstacle[];
}

interface HiddenMapDraft extends MapDraft {
  uid: number;
  name: string;
}

interface ChallengeDto {
  id: string;
  name: string;
}

const props = defineProps<{
  challengeId?: string | null;
}>();

const emit = defineEmits<{
  created: [id: string];
  saved: [id: string];
  cancel: [];
}>();

const isEditing = computed(() => Boolean(props.challengeId));
const isLoadingChallenge = ref(false);

const MAX_SIZE = 100;
const MAX_HIDDEN_MAPS = 20;
const MAX_PREVIEW_PX = 560;
const CELL_GAP_PX = 2;

const form = reactive({
  name: '',
  description: '',
  width: 10,
  height: 10,
  startX: 0,
  startY: 0,
  goalX: 9,
  goalY: 9,
  obstacles: [] as ChallengeObstacle[],
  hiddenMaps: [] as HiddenMapDraft[]
});

const obstacleDraft = reactive({ x: 0, y: 0 });
let hiddenMapUid = 0;
const isSubmitting = ref(false);
const errorMessages = ref<string[]>([]);
const successMessage = ref('');

const safeWidth = computed(() => clampDimension(form.width));
const safeHeight = computed(() => clampDimension(form.height));

const previewWidthPx = computed(() => {
  const maxCell = Math.floor((MAX_PREVIEW_PX - CELL_GAP_PX * (safeWidth.value - 1)) / safeWidth.value);
  const cell = Math.max(6, Math.min(28, maxCell));
  return cell * safeWidth.value + CELL_GAP_PX * (safeWidth.value - 1);
});

const cells = computed(() => {
  const result: ChallengeObstacle[] = [];
  for (let y = 0; y < safeHeight.value; y++) {
    for (let x = 0; x < safeWidth.value; x++) {
      result.push({ x, y });
    }
  }
  return result;
});

function clampDimension(value: unknown): number {
  const parsed = Number(value);
  if (!Number.isFinite(parsed)) return 1;
  return Math.min(MAX_SIZE, Math.max(1, Math.trunc(parsed)));
}

function clampCoordinate(value: unknown, maxExclusive: number): number {
  const parsed = Number(value);
  if (!Number.isFinite(parsed)) return 0;
  return Math.min(maxExclusive - 1, Math.max(0, Math.trunc(parsed)));
}

function previewWidthFor(widthInput: unknown): number {
  const width = clampDimension(widthInput);
  const maxCell = Math.floor((MAX_PREVIEW_PX - CELL_GAP_PX * (width - 1)) / width);
  const cell = Math.max(6, Math.min(28, maxCell));
  return cell * width + CELL_GAP_PX * (width - 1);
}

function cellsFor(map: MapDraft): ChallengeObstacle[] {
  const width = clampDimension(map.width);
  const height = clampDimension(map.height);
  const result: ChallengeObstacle[] = [];

  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      result.push({ x, y });
    }
  }

  return result;
}

function addHiddenMap() {
  if (form.hiddenMaps.length >= MAX_HIDDEN_MAPS) {
    errorMessages.value = [`Количество скрытых карт не должно превышать ${MAX_HIDDEN_MAPS}.`];
    return;
  }

  const width = safeWidth.value;
  const height = safeHeight.value;

  form.hiddenMaps.push({
    uid: ++hiddenMapUid,
    name: `Скрытая карта ${form.hiddenMaps.length + 1}`,
    width,
    height,
    startX: 0,
    startY: 0,
    goalX: Math.max(0, width - 1),
    goalY: Math.max(0, height - 1),
    obstacles: []
  });
}

function removeHiddenMap(index: number) {
  form.hiddenMaps.splice(index, 1);
}

function normalizeMap(map: HiddenMapDraft) {
  const width = clampDimension(map.width);
  const height = clampDimension(map.height);

  map.width = width;
  map.height = height;
  map.obstacles = map.obstacles.filter((obstacle) => obstacle.x < width && obstacle.y < height);
  map.startX = clampCoordinate(map.startX, width);
  map.startY = clampCoordinate(map.startY, height);
  map.goalX = clampCoordinate(map.goalX, width);
  map.goalY = clampCoordinate(map.goalY, height);
}

function removeMapObstacle(map: MapDraft, index: number) {
  map.obstacles.splice(index, 1);
}

function toggleMapObstacle(map: MapDraft, x: number, y: number) {
  if ((map.startX === x && map.startY === y) || (map.goalX === x && map.goalY === y)) {
    return;
  }

  const index = map.obstacles.findIndex((obstacle) => obstacle.x === x && obstacle.y === y);
  if (index >= 0) {
    map.obstacles.splice(index, 1);
  } else {
    map.obstacles.push({ x, y });
  }
}

function cellClassFor(map: MapDraft, cell: ChallengeObstacle) {
  return {
    start: map.startX === cell.x && map.startY === cell.y,
    goal: map.goalX === cell.x && map.goalY === cell.y,
    obstacle: map.obstacles.some((obstacle) => obstacle.x === cell.x && obstacle.y === cell.y)
  };
}

function isStart(x: number, y: number): boolean {
  return form.startX === x && form.startY === y;
}

function isGoal(x: number, y: number): boolean {
  return form.goalX === x && form.goalY === y;
}

function isObstacle(x: number, y: number): boolean {
  return form.obstacles.some((obstacle) => obstacle.x === x && obstacle.y === y);
}

function cellClass(cell: ChallengeObstacle) {
  return {
    start: isStart(cell.x, cell.y),
    goal: isGoal(cell.x, cell.y),
    obstacle: isObstacle(cell.x, cell.y)
  };
}

function toggleObstacle(x: number, y: number) {
  if (isStart(x, y) || isGoal(x, y)) return;

  const index = form.obstacles.findIndex((obstacle) => obstacle.x === x && obstacle.y === y);
  if (index >= 0) {
    form.obstacles.splice(index, 1);
  } else {
    form.obstacles.push({ x, y });
  }
}

function removeObstacle(index: number) {
  form.obstacles.splice(index, 1);
}

function addObstacle() {
  errorMessages.value = [];

  const x = Number(obstacleDraft.x);
  const y = Number(obstacleDraft.y);

  if (!Number.isInteger(x) || !Number.isInteger(y)) {
    errorMessages.value = ['Координаты препятствия должны быть целыми числами.'];
    return;
  }

  if (x < 0 || x >= safeWidth.value || y < 0 || y >= safeHeight.value) {
    errorMessages.value = ['Препятствие должно находиться внутри карты.'];
    return;
  }

  if (isStart(x, y)) {
    errorMessages.value = ['Стартовая точка не может совпадать с препятствием.'];
    return;
  }

  if (isGoal(x, y)) {
    errorMessages.value = ['Цель не может совпадать с препятствием.'];
    return;
  }

  if (isObstacle(x, y)) {
    errorMessages.value = ['Такое препятствие уже добавлено.'];
    return;
  }

  form.obstacles.push({ x, y });
}

async function submit() {
  errorMessages.value = [];
  successMessage.value = '';

  const clientErrors = validateForm();
  if (clientErrors.length > 0) {
    errorMessages.value = clientErrors;
    return;
  }

  isSubmitting.value = true;

  const payload = {
    name: form.name.trim(),
    description: form.description.trim(),
    width: form.width,
    height: form.height,
    startX: form.startX,
    startY: form.startY,
    goalX: form.goalX,
    goalY: form.goalY,
    obstacles: form.obstacles.map((obstacle) => ({ x: obstacle.x, y: obstacle.y })),
    hiddenMaps: form.hiddenMaps.map((map) => ({
      name: map.name.trim(),
      width: map.width,
      height: map.height,
      startX: map.startX,
      startY: map.startY,
      goalX: map.goalX,
      goalY: map.goalY,
      obstacles: map.obstacles.map((obstacle) => ({ x: obstacle.x, y: obstacle.y }))
    }))
  };

  try {
    if (isEditing.value && props.challengeId) {
      const { data } = await api.put<ChallengeAdmin>(
        `/challenges/${props.challengeId}`,
        payload
      );

      fillForm(data);
      successMessage.value = `Испытание «${data.name}» обновлено.`;
      emit('saved', data.id);
    } else {
      const { data } = await api.post<ChallengeDto>('/challenges', payload);

      successMessage.value = `Испытание «${data.name}» создано.`;
      resetForm(false);
      emit('created', data.id);
    }
  } catch (error) {
    errorMessages.value = describeErrors(error);
  } finally {
    isSubmitting.value = false;
  }
}

function validateForm(): string[] {
  const errors: string[] = [];

  if (!form.name.trim()) errors.push('Название обязательно.');
  if (!form.description.trim()) errors.push('Описание обязательно.');
  if (form.hiddenMaps.length > MAX_HIDDEN_MAPS) {
    errors.push(`Количество скрытых карт не должно превышать ${MAX_HIDDEN_MAPS}.`);
  }

  const width = Number(form.width);
  const height = Number(form.height);
  if (!Number.isInteger(width) || width < 1 || width > MAX_SIZE) {
    errors.push(`Ширина должна быть от 1 до ${MAX_SIZE}.`);
  }
  if (!Number.isInteger(height) || height < 1 || height > MAX_SIZE) {
    errors.push(`Высота должна быть от 1 до ${MAX_SIZE}.`);
  }

  if (Number.isInteger(width) && Number.isInteger(height) && errors.length === 0) {
    if (!Number.isInteger(form.startX) || form.startX < 0 || form.startX >= width) {
      errors.push('Стартовая точка должна находиться внутри карты.');
    }
    if (!Number.isInteger(form.startY) || form.startY < 0 || form.startY >= height) {
      errors.push('Стартовая точка должна находиться внутри карты.');
    }
    if (!Number.isInteger(form.goalX) || form.goalX < 0 || form.goalX >= width) {
      errors.push('Цель должна находиться внутри карты.');
    }
    if (!Number.isInteger(form.goalY) || form.goalY < 0 || form.goalY >= height) {
      errors.push('Цель должна находиться внутри карты.');
    }
    if (form.startX === form.goalX && form.startY === form.goalY) {
      errors.push('Цель не может совпадать со стартовой точкой.');
    }
    if (form.obstacles.some((o) => o.x === form.startX && o.y === form.startY)) {
      errors.push('Стартовая точка не может совпадать с препятствием.');
    }
    if (form.obstacles.some((o) => o.x === form.goalX && o.y === form.goalY)) {
      errors.push('Цель не может совпадать с препятствием.');
    }
  }

  errors.push(...validateHiddenMaps());

  return [...new Set(errors)];
}

function validateHiddenMaps(): string[] {
  const errors: string[] = [];

  form.hiddenMaps.forEach((map, index) => {
    const label = `Скрытая карта ${index + 1}`;
    const name = map.name.trim();

    if (!name) {
      errors.push(`${label}: название обязательно.`);
    } else if (name.length > 100) {
      errors.push(`${label}: название не должно превышать 100 символов.`);
    }

    const width = Number(map.width);
    const height = Number(map.height);

    if (!Number.isInteger(width) || width < 1 || width > MAX_SIZE) {
      errors.push(`${label}: ширина должна быть от 1 до ${MAX_SIZE}.`);
    }
    if (!Number.isInteger(height) || height < 1 || height > MAX_SIZE) {
      errors.push(`${label}: высота должна быть от 1 до ${MAX_SIZE}.`);
    }

    if (!Number.isInteger(width) || !Number.isInteger(height) || width < 1 || height < 1) {
      return;
    }

    if (!Number.isInteger(map.startX) || map.startX < 0 || map.startX >= width) {
      errors.push(`${label}: стартовая точка должна находиться внутри карты.`);
    }
    if (!Number.isInteger(map.startY) || map.startY < 0 || map.startY >= height) {
      errors.push(`${label}: стартовая точка должна находиться внутри карты.`);
    }
    if (!Number.isInteger(map.goalX) || map.goalX < 0 || map.goalX >= width) {
      errors.push(`${label}: цель должна находиться внутри карты.`);
    }
    if (!Number.isInteger(map.goalY) || map.goalY < 0 || map.goalY >= height) {
      errors.push(`${label}: цель должна находиться внутри карты.`);
    }
    if (map.startX === map.goalX && map.startY === map.goalY) {
      errors.push(`${label}: цель не может совпадать со стартовой точкой.`);
    }
    if (map.obstacles.some((o) => o.x === map.startX && o.y === map.startY)) {
      errors.push(`${label}: стартовая точка не может совпадать с препятствием.`);
    }
    if (map.obstacles.some((o) => o.x === map.goalX && o.y === map.goalY)) {
      errors.push(`${label}: цель не может совпадать с препятствием.`);
    }
  });

  return errors;
}

function describeErrors(error: unknown): string[] {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as
      | { errors?: unknown; message?: string; error?: string }
      | undefined;

    if (Array.isArray(data?.errors)) {
      return data.errors.map((item) => String(item));
    }
    if (typeof data?.errors === 'object' && data.errors !== null) {
      return Object.values(data.errors as Record<string, unknown>)
        .flat()
        .map((item) => String(item));
    }
    if (data?.message) return [data.message];
    if (data?.error) return [data.error];

    if (error.response?.status === 401) return ['Требуется авторизация администратора.'];
    if (error.response?.status === 403) return ['Недостаточно прав для создания испытания.'];

    return ['Не удалось создать испытание.'];
  }

  if (error instanceof Error) return [error.message];
  return ['Не удалось создать испытание.'];
}

function resetForm(clearMessages = true) {
  form.name = '';
  form.description = '';
  form.width = 10;
  form.height = 10;
  form.startX = 0;
  form.startY = 0;
  form.goalX = 9;
  form.goalY = 9;
  form.obstacles = [];
  form.hiddenMaps = [];
  obstacleDraft.x = 0;
  obstacleDraft.y = 0;

  if (clearMessages) {
    errorMessages.value = [];
    successMessage.value = '';
  }
}

function fillForm(data: ChallengeAdmin) {
  form.name = data.name;
  form.description = data.description;
  form.width = data.width;
  form.height = data.height;
  form.startX = data.startX;
  form.startY = data.startY;
  form.goalX = data.goalX;
  form.goalY = data.goalY;
  form.obstacles = data.obstacles.map((obstacle) => ({ x: obstacle.x, y: obstacle.y }));
  form.hiddenMaps = [...data.hiddenMaps]
    .sort((left, right) => left.position - right.position)
    .map((map) => ({
      uid: ++hiddenMapUid,
      name: map.name,
      width: map.width,
      height: map.height,
      startX: map.startX,
      startY: map.startY,
      goalX: map.goalX,
      goalY: map.goalY,
      obstacles: map.obstacles.map((obstacle) => ({ x: obstacle.x, y: obstacle.y }))
    }));
  obstacleDraft.x = 0;
  obstacleDraft.y = 0;
}

async function loadChallenge(id: string) {
  isLoadingChallenge.value = true;
  errorMessages.value = [];
  successMessage.value = '';

  try {
    const { data } = await api.get<ChallengeAdmin>(`/challenges/${id}/admin`);
    fillForm(data);
  } catch (error) {
    errorMessages.value = describeLoadErrors(error);
  } finally {
    isLoadingChallenge.value = false;
  }
}

function describeLoadErrors(error: unknown): string[] {
  if (axios.isAxiosError(error)) {
    if (error.response?.status === 401) return ['Требуется авторизация администратора.'];
    if (error.response?.status === 403) return ['Недостаточно прав для редактирования испытания.'];
    if (error.response?.status === 404) return ['Испытание не найдено.'];

    const data = error.response?.data as { errors?: unknown; message?: string } | undefined;
    if (Array.isArray(data?.errors)) return data.errors.map((item) => String(item));
    if (data?.message) return [data.message];

    return ['Не удалось загрузить испытание.'];
  }

  if (error instanceof Error) return [error.message];
  return ['Не удалось загрузить испытание.'];
}

watch(
  () => props.challengeId,
  (id) => {
    errorMessages.value = [];
    successMessage.value = '';

    if (!id) {
      resetForm(false);
      return;
    }

    void loadChallenge(id);
  },
  { immediate: true }
);

// Убираем препятствия, которые вышли за пределы карты после изменения размера,
// и подтягиваем старт/цель внутрь поля.
watch(
  () => [safeWidth.value, safeHeight.value] as const,
  ([width, height]) => {
    form.obstacles = form.obstacles.filter((o) => o.x < width && o.y < height);

    if (form.startX >= width) form.startX = width - 1;
    if (form.startY >= height) form.startY = height - 1;
    if (form.goalX >= width) form.goalX = width - 1;
    if (form.goalY >= height) form.goalY = height - 1;
  }
);
</script>

<style scoped>
.challenge-create-card {
  font-family: Arial, sans-serif;
  background-color: white;
  padding: 40px;
  border-radius: 16px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.1);
  max-width: 960px;
  width: 92%;
  margin: 0 auto;
  text-align: left;
  box-sizing: border-box;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 24px;
  padding-bottom: 16px;
  border-bottom: 2px solid #f0f0f0;
  flex-wrap: wrap;
  gap: 10px;
}

.card-header h2 {
  margin: 0;
  color: #333;
  font-size: 22px;
}

.endpoint-badge {
  font-family: monospace;
  font-size: 12px;
  background-color: #e9ecef;
  color: #555;
  padding: 5px 10px;
  border-radius: 6px;
  font-weight: 600;
}

/* Форма */
.challenge-form {
  display: flex;
  flex-direction: column;
  gap: 18px;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.form-field {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.form-field label {
  font-size: 13px;
  font-weight: 600;
  color: #555;
}

.form-field input,
.form-field textarea,
.obstacle-add-row input {
  padding: 10px 12px;
  border: 2px solid #e0e0e0;
  border-radius: 8px;
  font-size: 14px;
  font-family: inherit;
  transition: border-color 0.2s ease;
  box-sizing: border-box;
  width: 100%;
}

.form-field textarea {
  resize: vertical;
  min-height: 120px;
  line-height: 1.5;
}

.form-field input:focus,
.form-field textarea:focus,
.obstacle-add-row input:focus {
  outline: none;
  border-color: var(--accent-text);
}

.field-hint {
  margin: 0;
  font-size: 12px;
  color: #888;
}

.points-group {
  border: 1px solid #e9ecef;
  border-radius: 10px;
  padding: 14px 16px 16px;
  margin: 0;
}

.points-group legend {
  padding: 0 6px;
  font-size: 13px;
  font-weight: 600;
  color: #555;
}

/* Препятствия */
.obstacles-section {
  display: flex;
  flex-direction: column;
  gap: 12px;
  border: 1px solid #e9ecef;
  border-radius: 10px;
  padding: 16px;
}

.obstacles-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.section-title {
  font-size: 13px;
  font-weight: 600;
  color: #555;
}

/* Скрытые карты */
.hidden-maps-section {
  display: flex;
  flex-direction: column;
  gap: 14px;
  border: 1px solid #e9ecef;
  border-radius: 10px;
  padding: 16px;
  background-color: #fbfbfd;
}

.hidden-maps-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.hidden-maps-header .field-hint {
  margin-top: 4px;
  max-width: 640px;
}

.no-hidden-maps {
  font-size: 13px;
  color: #888;
  font-style: italic;
}

.hidden-map-list {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.hidden-map-card {
  display: flex;
  flex-direction: column;
  gap: 14px;
  border: 1px solid #dee2e6;
  border-radius: 10px;
  padding: 16px;
  background-color: white;
}

.hidden-map-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.hidden-map-head strong {
  font-size: 14px;
  color: #333;
}

.obstacle-add-row {
  display: flex;
  gap: 10px;
  align-items: center;
}

.obstacle-add-row input {
  width: 90px;
}

.no-obstacles {
  font-size: 13px;
  color: #888;
  font-style: italic;
}

.obstacles-list {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  max-height: 140px;
  overflow-y: auto;
}

.obstacle-chip {
  font-family: 'Consolas', 'Monaco', monospace;
  font-size: 12px;
  background-color: white;
  border: 1px solid #dee2e6;
  color: #555;
  padding: 3px 8px;
  border-radius: 6px;
  cursor: pointer;
  transition: all 0.15s ease;
}

.obstacle-chip:hover:not(:disabled) {
  border-color: #dc3545;
  color: #dc3545;
}

/* Карта */
.map-preview-wrapper {
  overflow-x: auto;
  padding: 4px 0;
}

.map-preview {
  display: grid;
  gap: 2px;
  background-color: #f1f3f5;
  padding: 2px;
  border-radius: 8px;
  max-width: 100%;
}

.map-cell {
  aspect-ratio: 1;
  border: none;
  border-radius: 2px;
  background-color: white;
  cursor: pointer;
  padding: 0;
  transition: background-color 0.12s ease;
}

.map-cell:hover:not(:disabled) {
  background-color: var(--accent-selected);
}

.map-cell.obstacle {
  background-color: #495057;
}

.map-cell.start {
  background-color: var(--accent);
  cursor: not-allowed;
}

.map-cell.goal {
  background-color: var(--accent);
  cursor: not-allowed;
}

/* Кнопки */
.form-actions {
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
  padding-top: 8px;
  border-top: 2px solid #f0f0f0;
}

.btn {
  padding: 10px 20px;
  font-size: 14px;
  border: none;
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.2s ease;
  font-weight: 500;
}

.btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.btn-primary {
  background-color: var(--accent);
  color: var(--accent-contrast);
}

.btn-primary:hover:not(:disabled) {
  background-color: var(--accent-strong);
}

.btn-secondary {
  background-color: #e9ecef;
  color: #333;
}

.btn-secondary:hover:not(:disabled) {
  background-color: #dde2e6;
}

.btn-small {
  padding: 6px 12px;
  font-size: 13px;
  background-color: #e9ecef;
  color: #333;
}

.btn-small:hover:not(:disabled) {
  background-color: #dde2e6;
}

.btn-danger {
  background-color: #f8d7da;
  color: #721c24;
}

.btn-danger:hover:not(:disabled) {
  background-color: #f5c6cb;
}

/* Сообщения */
.loading-message {
  margin-bottom: 20px;
  padding: 12px;
  background-color: var(--accent-highlight);
  color: var(--accent-text);
  border-radius: 8px;
  font-size: 14px;
}

.error-message {
  margin-bottom: 20px;
  padding: 12px;
  background-color: #f8d7da;
  color: #721c24;
  border-radius: 8px;
  font-size: 14px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.success-message {
  margin-bottom: 20px;
  padding: 12px;
  background-color: var(--accent-highlight);
  color: var(--accent-text);
  border-radius: 8px;
  font-size: 14px;
}

@media (max-width: 640px) {
  .challenge-create-card {
    padding: 24px;
  }

  .form-grid {
    grid-template-columns: 1fr;
  }

  .form-actions {
    flex-direction: column;
  }

  .btn {
    width: 100%;
  }
}
</style>
