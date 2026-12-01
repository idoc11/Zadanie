# Лабораторная работа: измерение характеристик C++-кода (Visual Studio, Eclipse)

Дисциплина «Метрики и качество программного обеспечения».

- **Отчёт:** [`Отчёт_по_лабораторной.docx`](Отчёт_по_лабораторной.docx) (PDF-версия рядом).
- **Код для анализа:** [`original/`](original/): классы `DataProcessor`, `Validator`, `Reporter` из методических указаний
  и добавленный четвёртый класс `Pipeline`.
- **Код после рефакторинга:** [`refactored/`](refactored/).

## Структура

```
Lab_Metrics/
├── CMakeLists.txt         — сборка двух программ: original_demo и refactored_demo
├── .project               — проект Eclipse CDT (File → Import → Existing Projects into Workspace)
├── original/              — исходный код (из методички + Pipeline)
├── refactored/            — код после рефакторинга
├── ide/
│   ├── eclipse/*.launch   — готовые конфигурации Run → External Tools (lizard, CCCC)
│   └── visual_studio.md   — подключение анализаторов к Visual Studio (External Tools, CppDepend)
├── tools/
│   ├── run_metrics.sh     — пересчитать все отчёты
│   └── method_metrics.py  — Холстед и индекс сопровождаемости (формула VS) по каждому методу
├── reports/               — отчёты lizard (txt/csv/html), CCCC (html/xml), multimetric (json)
└── screenshots/           — скриншоты Eclipse и HTML-отчётов
```

## Как повторить измерения

```bash
pip install lizard multimetric     # + cccc (apt install cccc / установщик для Windows)
./tools/run_metrics.sh
```

Проверка, что рефакторинг не изменил поведение:

```bash
cmake -S . -B build && cmake --build build
./build/original_demo > a.txt 2>&1; ./build/refactored_demo > b.txt 2>&1; diff a.txt b.txt   # пусто
```

## Основные результаты

| Метод | CC вручную | CC lizard (Eclipse) | MVG CCCC (VS) | MI (формула VS) до → после |
|---|---|---|---|---|
| DataProcessor::process | 7 | 7 | 7 | 53,8 → 71,1 |
| Validator::check | 5 | 5 | 7 | 64,7 → 71,2 |
| Reporter::report | 4 | 4 | 4 | 62,0 → 75,3 |
| Pipeline::run | 3 | 3 | 4 | 55,9 → 55,9 |

Выявленные причины расхождений:
- CCCC прибавляет 1 за каждый `return` вместо постоянной единицы;
- CCCC не распознаёт методы с `override`, `= default`, `constexpr` и разбирает `.h` как C;
- multimetric даёт неточную цикломатическую сложность;
- индекс сопровождаемости у multimetric и у Visual Studio считается по разным формулам.

## Скриншоты Eclipse

![lizard в Eclipse](screenshots/eclipse_lizard_original.png)
