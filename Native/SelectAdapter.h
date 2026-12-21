/* BDuongStacks change to SDL 3.4.22 D3D11_CreateDeviceResources.
 * Match the requested LUID, never a stale ordinal after a hotplug. */
result = IDXGIFactory2_EnumAdapters(data->dxgiFactory, 0, &dxgiAdapter);
const char *request = SDL_getenv("BD_DXGI_LUID");
if (SUCCEEDED(result) && request && SDL_strlen(request) == 16) {
    for (UINT i=0; i<64; i++) {
        IDXGIAdapter *candidate = NULL;
        DXGI_ADAPTER_DESC desc;
        if (FAILED(IDXGIFactory2_EnumAdapters(data->dxgiFactory,i,&candidate))) break;
        if (SUCCEEDED(IDXGIAdapter_GetDesc(candidate,&desc))) {
            char key[17];
            SDL_snprintf(key,sizeof(key),"%08X%08X",(unsigned)desc.AdapterLuid.HighPart,(unsigned)desc.AdapterLuid.LowPart);
            if (SDL_strcmp(key,request)==0) {
                IDXGIAdapter_Release(dxgiAdapter);
                dxgiAdapter=candidate;
                break;
            }
        }
        IDXGIAdapter_Release(candidate);
    }
}
