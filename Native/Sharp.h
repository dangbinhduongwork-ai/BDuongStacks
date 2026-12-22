#pragma once
#include <SDL3/SDL.h>
#ifdef __cplusplus
extern "C" {
#endif
bool bd_render(SDL_Renderer *renderer, SDL_Texture *texture, const SDL_FRect *src, const SDL_FRect *dst);
void bd_destroy(void);
void bd_frame(Uint64 start);
void bd_decoder(void *texture);
#ifdef __cplusplus
}
#endif
