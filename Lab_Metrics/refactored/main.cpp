// Демонстрационная программа: прогоняет набор входных данных через Pipeline.
// Вывод используется для проверки, что рефакторинг не изменил поведение.
#include <iostream>
#include <vector>
#include "Pipeline.h"

int main() {
    Pipeline pipeline;
    const std::vector<std::vector<double>> inputs = {
        {1.5, -2.0, 3.0},           // обычные данные
        {},                         // пустой набор -> исключение
        {5e6, 1.0},                 // значение вне диапазона
        std::vector<double>(1001, 1.0), // слишком много значений
        {-4.0, 0.0, 4.0},
    };
    for (const auto& data : inputs)
        for (int mode = 0; mode <= 2; ++mode) {
            double out = 0.0;
            bool ok = pipeline.run(data, mode, out);
            std::cout << "size=" << data.size() << " mode=" << mode
                      << " ok=" << ok << " out=" << out << "\n";
        }
    return 0;
}
