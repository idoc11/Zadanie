// Рефакторинг «Замена условного оператора полиморфизмом»:
// каждый режим обработки (бывший параметр mode) — отдельная стратегия.
#pragma once
#include <cmath>
#include <memory>
#include <vector>

class ProcessingStrategy {
public:
    virtual ~ProcessingStrategy() = default;
    virtual double apply(const std::vector<double>& data) const = 0;
};

// mode 0: сумма модулей (бывший цикл с if/else заменён на std::abs)
class AbsSumStrategy : public ProcessingStrategy {
public:
    double apply(const std::vector<double>& data) const override {
        double result = 0.0;
        for (double v : data) result += std::abs(v);
        return result;
    }
};

// mode 1: сумма квадратов
class SquareSumStrategy : public ProcessingStrategy {
public:
    double apply(const std::vector<double>& data) const override {
        double result = 0.0;
        for (double v : data) result += v * v;
        return result;
    }
};

// остальные режимы: первое значение
class FirstValueStrategy : public ProcessingStrategy {
public:
    double apply(const std::vector<double>& data) const override {
        return data.front();
    }
};

// Фабрика сохраняет прежний интерфейс с числовым режимом.
inline std::unique_ptr<ProcessingStrategy> makeStrategy(int mode) {
    switch (mode) {
        case 0: return std::make_unique<AbsSumStrategy>();
        case 1: return std::make_unique<SquareSumStrategy>();
        default: return std::make_unique<FirstValueStrategy>();
    }
}
