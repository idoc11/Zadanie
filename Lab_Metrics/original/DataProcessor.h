#pragma once
#include <vector>
#include <stdexcept>

class DataProcessor {
public:
    double process(const std::vector<double>& data, int mode) {
        if (data.empty()) throw std::invalid_argument("empty data");
        double result = 0.0;
        if (mode == 0) {
            for (double v : data) {
                if (v > 0) result += v;
                else result -= v;
            }
        } else if (mode == 1) {
            for (double v : data) {
                result += v * v;
            }
        } else {
            result = data[0];
        }
        return result;
    }
};
