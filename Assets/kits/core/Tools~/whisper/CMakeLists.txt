# whisper.cpp を静的に取り込んだ 1 つの共有ライブラリ gamekit_whisper を作る。
# whisper と ggml を別々の共有ライブラリにすると、置き場所を替えたときに依存の探し方が OS ごとに変わるので、1 つにまとめる。
cmake_minimum_required(VERSION 3.15)
project(gamekit_whisper C CXX)

if(NOT WHISPER_SOURCE_DIR)
  message(FATAL_ERROR "pass -DWHISPER_SOURCE_DIR=<whisper.cpp checkout>")
endif()

# 静的ライブラリを共有ライブラリへ入れるので、位置に依らないコードにする
set(CMAKE_POSITION_INDEPENDENT_CODE ON)
# Windows のプレイヤーに VC++ の再頒布パッケージを求めないよう、ランタイムを取り込む
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
set(BUILD_SHARED_LIBS OFF CACHE BOOL "" FORCE)
set(WHISPER_BUILD_TESTS OFF CACHE BOOL "" FORCE)
set(WHISPER_BUILD_EXAMPLES OFF CACHE BOOL "" FORCE)
set(WHISPER_BUILD_SERVER OFF CACHE BOOL "" FORCE)

add_subdirectory(${WHISPER_SOURCE_DIR} whisper EXCLUDE_FROM_ALL)

add_library(gamekit_whisper SHARED gamekit_whisper.c)
target_link_libraries(gamekit_whisper PRIVATE whisper)
set_target_properties(gamekit_whisper PROPERTIES C_VISIBILITY_PRESET hidden)
if(WIN32)
  # MinGW は既定で lib を前に付けるので、MSVC と同じ名前にそろえて、C# が探す名前を OS ごとに 1 つにする
  set_target_properties(gamekit_whisper PROPERTIES PREFIX "")
endif()
