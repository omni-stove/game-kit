// GameKit.Mesh が meshopt の C API を呼ぶ前に、ライブラリの版を確かめる入口。
// meshopt_simplify は版によって引数が増えたので、合わない版のライブラリを関数の形だけで見分けられない。
#include "meshoptimizer.h"

#if defined(_WIN32)
#define GKM_API __declspec(dllexport)
#else
#define GKM_API __attribute__((visibility("default")))
#endif

GKM_API int gkm_version(void) {
    return MESHOPTIMIZER_VERSION;
}
