// После рефакторинга: «Выделение метода» для проверки одного значения
// и замена ручного цикла стандартным алгоритмом std::all_of.
#pragma once
#include <algorithm>
#include <vector>

class Validator {
public:
    static constexpr std::size_t MaxSize = 1000;
    static constexpr double MaxAbsValue = 1e6;

    bool check(const std::vector<double>& data) const {
        return data.size() <= MaxSize &&
               std::all_of(data.begin(), data.end(), isInRange);
    }

private:
    static bool isInRange(double v) {
        return v >= -MaxAbsValue && v <= MaxAbsValue;
    }
};
