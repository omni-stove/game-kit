// WhisperSpeechRecognizer が P/Invoke で呼ぶ whisper.cpp の入口。
// whisper_full_params と whisper_context_params は値で渡す大きな構造体で、版ごとに項目が増えるので、
// C# で写さずにここで whisper.h のまま組み、C# には数と文字列とポインターだけの関数を見せる。
#include <stdlib.h>

#include "whisper.h"

#if defined(_WIN32)
#define GKW_API __declspec(dllexport)
#else
#define GKW_API __attribute__((visibility("default")))
#endif

// 関数の形を変えたら上げる。C# は合わない版のライブラリを読まずに、使えない理由を出す。
#define GKW_ABI 1

GKW_API int gkw_abi(void) {
    return GKW_ABI;
}

GKW_API const char * gkw_system_info(void) {
    return whisper_print_system_info();
}

GKW_API struct whisper_context * gkw_init(const char * model_path, int use_gpu) {
    struct whisper_context_params params = whisper_context_default_params();
    params.use_gpu = use_gpu != 0;
    return whisper_init_from_file_with_params(model_path, params);
}

GKW_API void gkw_free(struct whisper_context * ctx) {
    whisper_free(ctx);
}

GKW_API int gkw_lang_id(const char * code) {
    return whisper_lang_id(code);
}

GKW_API const char * gkw_lang_str(int id) {
    return whisper_lang_str(id);
}

static bool gkw_should_abort(void * user_data) {
    return user_data != NULL && *(volatile int *)user_data != 0;
}

// 候補の言語 id のうち、最も確からしいものを返す。調べられなければ負を返す。
GKW_API int gkw_detect(struct whisper_context * ctx, const float * samples, int n_samples, int n_threads, const int * lang_ids, int n_langs) {
    if (ctx == NULL || samples == NULL || lang_ids == NULL || n_langs <= 0) {
        return -1;
    }

    if (whisper_pcm_to_mel(ctx, samples, n_samples, n_threads) != 0) {
        return -1;
    }

    const int n_all = whisper_lang_max_id() + 1;
    float * probs = (float *)malloc(sizeof(float) * (size_t)n_all);
    if (probs == NULL) {
        return -1;
    }

    int best = -1;
    if (whisper_lang_auto_detect(ctx, 0, n_threads, probs) >= 0) {
        float best_p = -1.0f;
        for (int i = 0; i < n_langs; i++) {
            const int id = lang_ids[i];
            if (id >= 0 && id < n_all && probs[id] > best_p) {
                best_p = probs[id];
                best = id;
            }
        }
    }

    free(probs);
    return best;
}

// abort_flag が 0 でなくなると途中でやめ、負を返す。
GKW_API int gkw_transcribe(
    struct whisper_context * ctx, const float * samples, int n_samples, const char * language, int n_threads, const char * initial_prompt,
    volatile int * abort_flag) {
    if (ctx == NULL || samples == NULL) {
        return -1;
    }

    struct whisper_full_params params = whisper_full_default_params(WHISPER_SAMPLING_GREEDY);
    params.n_threads = n_threads;
    params.language = language;
    params.detect_language = false;
    params.translate = false;
    // 命令は 1 区切りごとに独立しているので、前の区切りの文を手がかりにさせない
    params.no_context = true;
    params.single_segment = true;
    params.no_timestamps = true;
    params.print_progress = false;
    params.print_realtime = false;
    params.print_timestamps = false;
    params.print_special = false;
    params.initial_prompt = (initial_prompt != NULL && initial_prompt[0] != '\0') ? initial_prompt : NULL;
    params.abort_callback = gkw_should_abort;
    params.abort_callback_user_data = (void *)abort_flag;
    return whisper_full(ctx, params, samples, n_samples);
}

GKW_API int gkw_segment_count(struct whisper_context * ctx) {
    return whisper_full_n_segments(ctx);
}

GKW_API const char * gkw_segment_text(struct whisper_context * ctx, int index) {
    return whisper_full_get_segment_text(ctx, index);
}
