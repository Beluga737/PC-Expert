# PC Expert

3D-симулятор сборки ПК на Unity **6000.3.31f1 LTS** (URP). Игрок собирает компьютер из комплектующих
под три заказа клиентов, проходит проверку совместимости и запускает BIOS POST.

## Запуск

1. Откройте проект `~/Projects/PC Expert` в Unity Hub (или `unity open "~/Projects/PC Expert"`).
2. Откройте сцену `Assets/Scenes/Main.unity` (она уже добавлена в Build Settings).
3. Нажмите **Play**.

На сцене находится один объект `GameController` — вся мастерская, камера, UI, модели и свет
собираются в рантайме из `Assets/Resources` и кода в `Assets/Scripts`.

## Управление

**Десктоп:**
- **ЛКМ по карточке в каталоге** — выбрать деталь; кнопка **Установить / Заменить** ставит её в сборку.
- **ЛКМ по установленной детали в 3D** — выбрать категорию этой детали.
- **ПКМ + перетаскивание** (или перетаскивание ЛКМ по пустому месту) — вращение камеры.
- **Колесо мыши** — приближение/отдаление, **R** — сбросить камеру.

**Телефон (Android, landscape):**
- **Тап по карточке / кнопке** — выбрать и установить деталь.
- **Тап по установленной детали в 3D** — выбрать её категорию.
- **Перетаскивание одним пальцем** по свободной области — вращение камеры.
- **Щипок двумя пальцами** — приближение/отдаление.

## Android-сборка

- APK: `Builds/PCExpert.apk` (IL2CPP, ARM64, package `com.beluga.pcexpert`, landscape-only).
- Сборка из консоли (редактор Unity при этом должен быть закрыт):
  ```sh
  unity build "$HOME/Projects/PC Expert" --target Android \
    --execute-method BuildAndroid.PerformBuild \
    -o "$HOME/Projects/PC Expert/Builds/PCExpert.apk" --android-export-type apk
  ```
  Метод `BuildAndroid.PerformBuild` (`Assets/Editor/BuildAndroid.cs`) применяет настройки Player Settings и собирает APK.
- Установка на подключённый по ADB телефон:
  ```sh
  ~/Android/Sdk/platform-tools/adb install -r "$HOME/Projects/PC Expert/Builds/PCExpert.apk"
  ~/Android/Sdk/platform-tools/adb shell monkey -p com.beluga.pcexpert -c android.intent.category.LAUNCHER 1
  ```
- На телефоне включается отдельная мобильная раскладка UI (крупные карточки и кнопки, каталог 4×2, увеличенный модальный экран результата и BIOS-терминала), а камера кадрируется так, чтобы корпус ПК был правее панели каталога.

## Геймплей

- 8 категорий: корпус, материнская плата, процессор, кулер, ОЗУ, видеокарта, накопитель, БП.
- 26 комплектующих с характеристиками (цена, TDP/мощность, длина GPU, тип памяти, сокет и т.д.).
- Проверка совместимости: сокет CPU ↔ плата, DDR4/DDR5, TDP кулера, длина GPU ↔ корпус,
  форм-фактор ATX, требования к M.2, мощность БП против суммарного энергопотребления.
- При замене материнской платы/процессора/корпуса несовместимые или зависимые детали снимаются
  автоматически (с уведомлением).
- 3 заказа: «Офис для бухгалтерии» (бюджет 50 000 ₽, балл ≥ 100), «Игровой ПК для стримов»
  (125 000 ₽, ≥ 230), «Станция для рендера и ИИ» (215 000 ₽, ≥ 350).
- Запуск ПК: BIOS POST с проверкой железа, раскрутка вентиляторов, RGB-подсветка, экран монитора
  и итоговый экран с вердиктом по бюджету и производительности.

## Структура

```
Assets/
  Scenes/Main.unity            — единственная сцена (точка входа GameController)
  Scripts/
    Core/PartCatalog.cs        — каталог деталей, заказы, категории
    Core/BuildState.cs         — состояние сборки, правила совместимости, каскадное снятие
    Game/GameController.cs     — игровой цикл, установка/снятие, boot-последовательность
    Game/RigView.cs            — отображение деталей в 3D, вентиляторы, клики по слотам
    Game/WorkshopBuilder.cs    — комната, стол, свет, пост-обработка, реквизит, монитор
    Game/OrbitCamera.cs        — орбитальная камера
    Game/Palette.cs            — палитра PBR-материалов для моделей
    UI/GameUI.cs               — весь интерфейс (uGUI), собранный кодом; десктопная и мобильная раскладки
    UI/UiHit.cs                — проверка «палец/курсор над UI» для мыши и тача
  Editor/BuildAndroid.cs       — точка входа для CLI-сборки APK
  Resources/Core/              — материалы-якоря, чтобы шейдеры URP Lit и Skybox попали в билд
  Resources/
    PCParts/                   — 30 FBX-моделей (комплектующие, монитор, клавиатура, мышь, коврик)
    Props/                     — CC0-модели Poly Haven с текстурами (стол, лампа, кресло и т.д.)
    Sky/small_workshop_2k.hdr  — CC0 HDRI Poly Haven для освещения/отражений
    Fonts/                     — Noto Sans и JetBrains Mono (OFL)
Tools/Blender/build_pc_parts.py — процедурный генератор всех FBX-моделей для Blender 4.5
```

## Технические заметки

- В проекте установлен пакет **MCP for Unity** (`com.coplaydev.unity-mcp` v10.3.0). Сервер MCP
  запускается из окна `Window → MCP for Unity → Start Server` и слушает `http://localhost:8080/mcp`
  (в OpenCode прописан как `unityMCP`).
- Blender 4.5 LTS установлен в `~/.local/opt/blender-4.5.18-linux-x64`, аддон **MCP for Blender**
  автозапускает сокет-сервер на `localhost:9876` при открытии Blender. Модели пересобираются
  скриптом `Tools/Blender/build_pc_parts.py` (можно запустить через MCP-инструмент
  `execute_blender_code`, выполнив `exec(open(path).read()); build_models()`).
- Материалы FBX-деталей ссылаются на имена из `Palette.cs` и заменяются на URP/Lit в рантайме.
