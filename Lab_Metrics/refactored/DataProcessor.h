// После рефакторинга: метод только проверяет вход и делегирует расчёт стратегии.
#pragma once
#include <stdexcept>
#include <vector>
#include "ProcessingStrategy.h"

class DataProcessor {
public:
    double process(const std::vector<double>& data, int mode) const {
        if (data.empty()) throw std::invalid_argument("empty data");
        return makeStrategy(mode)->apply(data);
    }
};
