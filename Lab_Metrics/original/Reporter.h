#pragma once
#include <iostream>
#include <string>

class Reporter {
public:
    void report(const std::string& msg, int level) {
        switch (level) {
            case 0: std::cout << "[INFO] " << msg << std::endl; break;
            case 1: std::cerr << "[WARN] " << msg << std::endl; break;
            case 2: std::cerr << "[ERROR] " << msg << std::endl; break;
            default: std::cout << msg << std::endl;
        }
    }
};
