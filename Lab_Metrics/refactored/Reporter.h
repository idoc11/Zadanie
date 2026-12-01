// После рефакторинга: выбор префикса и потока вынесен в отдельные методы,
// дублирование вывода (три одинаковые строки с std::endl) устранено.
#pragma once
#include <iostream>
#include <string>

class Reporter {
public:
    void report(const std::string& msg, int level) const {
        streamFor(level) << prefixFor(level) << msg << std::endl;
    }

private:
    static const char* prefixFor(int level) {
        switch (level) {
            case 0: return "[INFO] ";
            case 1: return "[WARN] ";
            case 2: return "[ERROR] ";
            default: return "";
        }
    }

    static std::ostream& streamFor(int level) {
        return (level == 1 || level == 2) ? std::cerr : std::cout;
    }
};
