# Ассеты и лицензии

## Poly Haven (CC0)

Модели (FBX + текстуры 1k), лицензия CC0 1.0 — https://polyhaven.com/license:

- `metal_office_desk` — рабочий стол
- `modern_arm_chair_01` — офисное кресло
- `metal_toolbox` — металлический ящик для инструментов
- `metal_tool_chest` — инструментальный шкаф
- `retro_multimeter` — мультиметр
- `circuit_board` — печатная плата (декор)

HDRI:

- `small_workshop` (2k) — окружение и отражения

## Шрифты

- **Noto Sans** (Regular / Medium / Bold) — SIL Open Font License 1.1
- **JetBrains Mono** (Regular / Bold) — SIL Open Font License 1.1

## Звуки — Kenney (CC0)

Звуковые эффекты в `Assets/Resources/Audio` взяты из бесплатных наборов Kenney, лицензия CC0 1.0 — https://kenney.nl/license:

- **UI Audio** — `hover.ogg`
- **Interface Sounds** — `click.ogg`, `select.ogg`, `toggle.ogg`, `nav.ogg`, `open.ogg`, `back.ogg`, `maximize.ogg`, `minimize.ogg`, `close.ogg`, `drop.ogg`, `confirm.ogg`, `confirm_soft.ogg`, `boot_ready.ogg`, `fanfare.ogg`, `error.ogg`, `error_long.ogg`, `bong.ogg`, `tick.ogg`
- **Digital Audio** — `power_on.ogg`, `power_off.ogg`, `test_start.ogg`, `boot_beep.ogg`
- **Sci-Fi Sounds** — `fan_loop.ogg`, `test_loop.ogg`, `impact.ogg`

Файлы переименованы для использования в игре; список соответствий — в `Assets/Resources/Audio/LICENSE_Kenney.txt`.

## Шейдеры

Собственные процедурные шейдеры URP в `Assets/Resources/Shaders/`:

- `FloorWood.shader` — дубовый пол (доски, текстура волокон, швы, блики);
- `RugKilim.shader` — тканый ковёр с орнаментом;
- `NightWindow.shader` — живое окно: день/закат/ночь/рассвет, облака, солнце и луна, сезонные темы (снег, лепестки, светлячки, листья, дождь);
- `RGBFlow.shader` — переливающаяся RGB-подсветка комплектующих;
- `MonitorOverlay.shader` — сканлайны, блик стекла и виньетка на экране монитора.

Использованные открытые референсы (подробности и лицензии — в `Assets/Shaders/THIRD_PARTY.md`):

- **Cyanilux / URP_ShaderCodeTemplates** — CC0 1.0, структура PBR- и теневых проходов URP.
- **fmihalcioiu / unity-vhs-screen-effect** — MIT, идея сканлайнов и блика для оверлея монитора.

## Методика

- **unslop** — Дамир Соколовский ([@heydamir](https://x.com/heydamir)), лицензия CC BY 4.0. Использована для аудита и оформления интерфейса v0.6; отчёт — `Docs/UNSLOP_v0.6.md`.

## Собственные ассеты

3D-модели комплектующих (корпуса, материнские платы, процессоры, кулеры, ОЗУ, видеокарты,
блоки питания, накопители, монитор, клавиатура, мышь, коврик, настольная лампа) сгенерированы процедурно в Blender
4.5 скриптом `Tools/Blender/build_pc_parts.py` и экспортированы в `Assets/Resources/PCParts`.
