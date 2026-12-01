#pragma once
#include <vector>

class Validator {
public:
    bool check(const std::vector<double>& data) {
        if (data.size() > 1000) return false;
        for (double v : data) {
            if (v < -1e6 || v > 1e6) return false;
        }
        return true;
    }
};
