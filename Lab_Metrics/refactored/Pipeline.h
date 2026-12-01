// Четвёртый класс (без изменений: его метрики и так в норме).
// объединяет проверку, обработку и вывод результата.
#pragma once
#include <string>
#include <vector>
#include <stdexcept>
#include "DataProcessor.h"
#include "Validator.h"
#include "Reporter.h"

class Pipeline {
public:
    bool run(const std::vector<double>& data, int mode, double& out) {
        if (!validator.check(data)) {
            reporter.report("validation failed", 2);
            return false;
        }
        try {
            out = processor.process(data, mode);
            reporter.report("mode " + std::to_string(mode) + ": result = " + std::to_string(out), 0);
            return true;
        } catch (const std::invalid_argument& e) {
            reporter.report(e.what(), 2);
            return false;
        }
    }

private:
    Validator validator;
    DataProcessor processor;
    Reporter reporter;
};
