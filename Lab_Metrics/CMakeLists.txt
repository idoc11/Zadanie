# Лабораторная работа: измерение характеристик кода (C++)
# Visual Studio: File -> Open -> Folder (или CMake -> Generate .sln: cmake -G "Visual Studio 17 2022" -B build)
# Eclipse CDT:   File -> Import -> C/C++ -> Existing Code as Makefile Project / CMake Project
cmake_minimum_required(VERSION 3.16)
project(CodeMetricsLab CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

add_executable(original_demo   original/main.cpp)
target_include_directories(original_demo PRIVATE original)

add_executable(refactored_demo refactored/main.cpp)
target_include_directories(refactored_demo PRIVATE refactored)
