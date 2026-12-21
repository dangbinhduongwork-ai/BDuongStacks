// Optional GPU timestamps. One result in flight, no busy wait, no explicit flush.
// Sample at most once per eight frames. Unavailable/disjoint results stay unknown.
struct Meter {
    Ref<ID3D11Query> interval,start,finish;
    bool ready=false,pending=false;
    unsigned frame=0;
    void init(ID3D11Device* dev) {
        D3D11_QUERY_DESC desc={D3D11_QUERY_TIMESTAMP_DISJOINT,0};
        if(FAILED(dev->CreateQuery(&desc,interval.put())))return;
        desc.Query=D3D11_QUERY_TIMESTAMP;
        ready=SUCCEEDED(dev->CreateQuery(&desc,start.put())) &&
              SUCCEEDED(dev->CreateQuery(&desc,finish.put()));
    }
    bool begin(ID3D11DeviceContext* ctx,volatile LONG* page){
        if(!ready || !page || (frame++ % 8))return false;
        if(pending){
            D3D11_QUERY_DATA_TIMESTAMP_DISJOINT frequency{};
            UINT64 a=0,b=0;
            const UINT flags=D3D11_ASYNC_GETDATA_DONOTFLUSH;
            if(ctx->GetData(interval.value,&frequency,sizeof frequency,flags)!=S_OK ||
               ctx->GetData(start.value,&a,sizeof a,flags)!=S_OK ||
               ctx->GetData(finish.value,&b,sizeof b,flags)!=S_OK)return false;
            if(!frequency.Disjoint && frequency.Frequency && b>a){
                auto us=(b-a)*1000000.0/frequency.Frequency;
                if(us>0 && us<1000000){
                    page[2]=(LONG)(us+.5);
                    InterlockedIncrement(&page[3]);
                }
            }
        }
        ctx->Begin(interval.value);
        ctx->End(start.value);
        return true;
    }
    void end(ID3D11DeviceContext* ctx){
        ctx->End(finish.value);
        ctx->End(interval.value);
        pending=true;
    }
};
