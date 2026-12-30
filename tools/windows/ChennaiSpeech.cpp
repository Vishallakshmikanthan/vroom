#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <sapi.h>

#include <shlwapi.h>
#include <wrl/client.h>
using Microsoft::WRL::ComPtr;

// Called from a worker thread. Return mono PCM, never touch the default audio device.
extern "C" __declspec(dllexport) int ReadChennaiLine(const wchar_t* text,int female,int rate,short* output,int count){
    if(!text||!output||count<=0)return 0;
    HRESULT init=CoInitializeEx(nullptr,COINIT_MULTITHREADED);
    if(FAILED(init)&&init!=RPC_E_CHANGED_MODE)return 0;
    int samples=0;
    {
        ComPtr<ISpVoice> voice;
        ComPtr<ISpStream> stream;
        ComPtr<IStream> memory;
        memory.Attach(SHCreateMemStream(nullptr,0));
        WAVEFORMATEX fmt={WAVE_FORMAT_PCM,1,22050,44100,2,16,0};
        if(memory&&SUCCEEDED(CoCreateInstance(CLSID_SpVoice,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&voice)))&&
            SUCCEEDED(CoCreateInstance(CLSID_SpStream,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&stream)))&&
            SUCCEEDED(stream->SetBaseStream(memory.Get(),SPDFID_WaveFormatEx,&fmt))&&
            SUCCEEDED(voice->SetOutput(stream.Get(),FALSE))){
            ComPtr<ISpObjectToken> token;
            ComPtr<ISpObjectTokenCategory> cat;
            ComPtr<IEnumSpObjectTokens> list;
            if(SUCCEEDED(CoCreateInstance(CLSID_SpObjectTokenCategory,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&cat)))&&
               SUCCEEDED(cat->SetId(SPCAT_VOICES,FALSE))&&
               SUCCEEDED(cat->EnumTokens(female?L"Gender=Female":L"Gender=Male",L"Language=4009",&list))&&
               SUCCEEDED(list->Item(0,&token)))
                voice->SetVoice(token.Get());
            voice->SetRate(rate);
            if(SUCCEEDED(voice->Speak(text,SPF_IS_NOT_XML,nullptr))){
                ULONG bytes=0;
                LARGE_INTEGER start={};
                if(SUCCEEDED(memory->Seek(start,STREAM_SEEK_SET,nullptr))&&
                   SUCCEEDED(memory->Read(output,count*2,&bytes)))samples=bytes/2;
            }
        }
    }
    if(SUCCEEDED(init))CoUninitialize();
    return samples;
}
