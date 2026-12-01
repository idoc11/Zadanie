#!/usr/bin/env python3
"""
Расчёт метрик по каждому методу C++:
  * цикломатическая сложность (CCN) и NLOC — из lizard;
  * метрики Холстеда — по токенам исходного текста метода (лексер pygments);
  * индекс сопровождаемости по формуле, которую использует Visual Studio:
        MI = max(0, (171 - 5.2*ln(V) - 0.23*CC - 16.2*ln(LOC)) * 100 / 171)

Соглашение о подсчёте операторов и операндов Холстеда:
  операторы — ключевые слова (if, for, return, const, double …), знаки операций
              и открывающие скобки ( [ { (пара скобок считается одним оператором);
  операнды  — идентификаторы (имена переменных, функций, типов) и литералы;
  не считаются — комментарии, пробелы, ';', ',' и закрывающие скобки.
  Составные операторы (||, <<, +=, :: …) считаются одним оператором; угловые скобки
  шаблонов (std::vector<double>) лексер не отличает от операций сравнения.

Использование:  python3 method_metrics.py <папка_с_кодом> <файл_json>
"""
import json
import math
from collections import Counter
import sys
from pathlib import Path

import lizard
from pygments.lexers import CppLexer
from pygments.token import Comment, Keyword, Literal, Name, Operator, Punctuation, Text

SKIP_PUNCT = {";", ",", ")", "]", "}"}


MULTI_CHAR_OPS = {"||", "&&", "<=", ">=", "==", "!=", "<<", ">>", "+=", "-=", "*=", "/=",
                  "::", "->", "++", "--"}


def tokens(code: str):
    """Токены pygments: составные операторы (||, <<, += …) и части строкового литерала склеиваются."""
    result = []
    for ttype, value in CppLexer().get_tokens(code):
        if result and ttype in Operator and result[-1][0] in Operator \
                and result[-1][1] + value in MULTI_CHAR_OPS:
            result[-1] = (result[-1][0], result[-1][1] + value)
        elif result and ttype in Literal.String and result[-1][0] in Literal.String:
            # строковый литерал лексер выдаёт частями: " текст " — склеиваем в один операнд
            result[-1] = (Literal.String, result[-1][1] + value)
        else:
            result.append((ttype, value))
    return result


def halstead(code: str) -> dict:
    operators, operands = [], []
    for ttype, value in tokens(code):
        value = value.strip()
        if not value or ttype in Comment or ttype in Text:
            continue
        if ttype in Keyword or ttype in Operator:
            operators.append(value)
        elif ttype in Punctuation:
            if value not in SKIP_PUNCT:
                operators.append(value)
        elif ttype in Name or ttype in Literal:
            operands.append(value)
    n1, n2 = len(set(operators)), len(set(operands))
    N1, N2 = len(operators), len(operands)
    n, N = n1 + n2, N1 + N2
    volume = N * math.log2(n) if n > 1 else 0.0
    difficulty = (n1 / 2) * (N2 / n2) if n2 else 0.0
    effort = difficulty * volume
    return {
        "n1": n1, "n2": n2, "N1": N1, "N2": N2,
        "vocabulary": n, "length": N,
        "volume": round(volume, 2),
        "difficulty": round(difficulty, 2),
        "effort": round(effort, 1),
        "time_sec": round(effort / 18, 1),
        "bugs": round(volume / 3000, 3),
        "operators": dict(sorted(Counter(operators).items())),
        "operands": dict(sorted(Counter(operands).items())),
    }


def mi_visual_studio(volume: float, cc: int, loc: int) -> float:
    raw = 171 - 5.2 * math.log(volume) - 0.23 * cc - 16.2 * math.log(loc)
    return round(max(0.0, raw * 100 / 171), 1)


def main(src_dir: str, out_file: str) -> None:
    result = []
    for path in sorted(Path(src_dir).glob("*.[hc]*")):
        lines = path.read_text(encoding="utf-8").splitlines()
        info = lizard.analyze_file(str(path))
        for f in info.function_list:
            code = "\n".join(lines[f.start_line - 1:f.end_line])
            h = halstead(code)
            result.append({
                "file": path.name,
                "function": f.name,
                "start": f.start_line,
                "end": f.end_line,
                "ccn": f.cyclomatic_complexity,
                "nloc": f.nloc,
                "params": len(f.parameters),
                "tokens": f.token_count,
                "halstead": h,
                "mi_vs": mi_visual_studio(h["volume"], f.cyclomatic_complexity, f.nloc),
            })
    Path(out_file).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{'Метод':40} {'CCN':>4} {'NLOC':>5} {'V':>8} {'D':>6} {'E':>9} {'MI(VS)':>7}")
    for r in result:
        h = r["halstead"]
        print(f"{r['function']:40} {r['ccn']:>4} {r['nloc']:>5} {h['volume']:>8} {h['difficulty']:>6} {h['effort']:>9} {r['mi_vs']:>7}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
