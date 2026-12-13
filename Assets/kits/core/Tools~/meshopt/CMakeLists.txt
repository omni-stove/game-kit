# meshoptimizer の src を 1 つの共有ライブラリ gamekit_meshopt にまとめる。
# upstream の MESHOPT_BUILD_SHARED_LIBS では OS とコンパイラーごとに名前が変わるので、C# が探す名前を 1 つにそろえるためにここで組む。
cmake_minimum_required(VERSION 3.15)
project(gamekit_meshopt C CXX)

if(NOT MESHOPT_SOURCE_DIR)
  message(FATAL_ERROR "pass -DMESHOPT_SOURCE_DIR=<meshoptimizer checkout>")
endif()

if(NOT EXISTS "${MESHOPT_SOURCE_DIR}/src/meshoptimizer.h")
  message(FATAL_ERROR "${MESHOPT_SOURCE_DIR} has no src/meshoptimizer.h")
endif()

# Windows のプレイヤーに VC++ の再頒布パッケージを求めないよう、ランタイムを取り込む
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")

file(GLOB MESHOPT_SOURCES CONFIGURE_DEPENDS "${MESHOPT_SOURCE_DIR}/src/*.cpp")

add_library(gamekit_meshopt SHARED gamekit_meshopt.c ${MESHOPT_SOURCES})
target_include_directories(gamekit_meshopt PRIVATE "${MESHOPT_SOURCE_DIR}/src")
set_target_properties(gamekit_meshopt PROPERTIES
  C_VISIBILITY_PRESET hidden
  CXX_VISIBILITY_PRESET hidden
  VISIBILITY_INLINES_HIDDEN ON)
if(WIN32)
  target_compile_definitions(gamekit_meshopt PRIVATE "MESHOPTIMIZER_API=__declspec(dllexport)")
  # MinGW は既定で lib を前に付けるので、MSVC と同じ名前にそろえる
  set_target_properties(gamekit_meshopt PROPERTIES PREFIX "")
else()
  target_compile_definitions(gamekit_meshopt PRIVATE "MESHOPTIMIZER_API=__attribute__((visibility(\"default\")))")
endif()
