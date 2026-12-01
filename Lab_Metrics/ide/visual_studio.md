# Подключение анализаторов метрик к Visual Studio (C++)

Встроенная команда **Analyze → Calculate Code Metrics** работает только для управляемых проектов
(C#, VB.NET) и для native C++ выдаёт сообщение о неподдерживаемом типе проекта. Поэтому метрики
C++ в Visual Studio получают сторонними средствами.

## Вариант 1. CppDepend (если доступна лицензия или пробная версия)

1. Установить CppDepend с сайта разработчика; во время установки отметить интеграцию с Visual Studio.
2. Открыть проект: **File → Open → Folder…** → папка `Lab_Metrics` (CMake-проект),
   либо сгенерировать решение: `cmake -G "Visual Studio 17 2022" -B build` и открыть `build/CodeMetricsLab.sln`.
3. **Extensions → CppDepend → Analyze Solution** (в старых версиях — меню **CppDepend**).
4. В отчёте открыть разделы *Methods* и *Types*: Cyclomatic Complexity, NbLinesOfCode,
   Afferent/Efferent Coupling (Ca/Ce), LCOM. Сохранить отчёт: **Export → HTML/CSV**.

## Вариант 2. Внешние утилиты через Tools → External Tools (бесплатно)

Методические указания (п. 3) допускают «внешнюю утилиту, интегрируемую в VS».

### Установка утилит

```
pip install lizard          # цикломатическая сложность, NLOC, число параметров
pip install multimetric     # метрики Холстеда, индекс сопровождаемости
```
CCCC (сцепление, CBO, WMC, fan-in/fan-out): установщик для Windows — пакет `cccc` с SourceForge.

### Настройка

**Tools → External Tools… → Add**

| Поле | lizard | CCCC |
|---|---|---|
| Title | `Метрики: lizard` | `Метрики: CCCC` |
| Command | `python.exe` (или полный путь к `lizard.exe`) | `C:\Program Files\CCCC\cccc.exe` |
| Arguments | `-m lizard -l cpp original` | `--outdir=reports\original\cccc original\*.h original\main.cpp` |
| Initial directory | `$(SolutionDir)` | `$(SolutionDir)` |
| Use Output window | ✔ | ✔ |

После этого команды появляются в меню **Tools**, а результат выводится в окно **Output**.
HTML-отчёт CCCC открывается из `reports\original\cccc\cccc.html`.

Для версии после рефакторинга в аргументах заменить `original` на `refactored`.

## Что снять для отчёта

1. Окно **External Tools** с заполненными полями.
2. Окно **Output** с результатом lizard.
3. Открытый `cccc.html` (раздел *Procedural Metrics Summary*).
